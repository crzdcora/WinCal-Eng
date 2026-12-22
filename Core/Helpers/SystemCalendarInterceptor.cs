using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Interop;
using System.Windows.Threading;

namespace WinCal.Core.Helpers;

public class SystemCalendarInterceptor : IDisposable
{
    private IntPtr _hook, _mouseHook;
    private GCHandle _gcHandle;
    private readonly Dispatcher _dispatcher;
    private Action? _showPopupCallback;
    private Func<bool>? _hideIfVisible;
    private bool _disposed, _swallowedDown;
    private DateTime _lastInterceptTime;
    private static readonly TimeSpan InterceptCooldown = TimeSpan.FromMilliseconds(500);
    private readonly HashSet<IntPtr> _hiddenWindows = new();
    private readonly List<Window> _panels = new();
    private readonly HashSet<Window> _watched = new();
    private System.Threading.Timer? _clockTimer;
    private LowLevelMouseProc? _mouseProc;
    private volatile RECT[] _xamlClockRects = Array.Empty<RECT>();

    private static readonly HashSet<string> CalendarTitles = new(StringComparer.OrdinalIgnoreCase)
    {
        "Date and Time Information",
    };

    // ── constants ──
    private const int WH_MOUSE_LL = 14;
    private const int WM_LBUTTONDOWN = 0x0201, WM_LBUTTONUP = 0x0202;
    private const int WM_RBUTTONDOWN = 0x0204, WM_MBUTTONDOWN = 0x0207;
    private const uint GA_ROOT = 2;
    private const int GWL_EXSTYLE = -20;
    private const long WS_EX_NOACTIVATE = 0x08000000L, WS_EX_TOOLWINDOW = 0x00000080L, WS_EX_APPWINDOW = 0x00040000L;
    private const uint EVENT_OBJECT_SHOW = 0x8002, EVENT_OBJECT_CREATE = 0x8001, EVENT_OBJECT_UNCLOAK = 0x8018;
    private const uint EVENT_OBJECT_STATECHANGE = 0x800A, EVENT_OBJECT_NAMECHANGE = 0x800C, EVENT_MAX = 0x80FF;
    private const int WINEVENT_OUTOFCONTEXT = 0, SW_HIDE = 0, SW_SHOW = 5;
    private static readonly IntPtr PerMonitorAwareV2 = new(-4);

    // ── P/Invoke ──
    private delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);
    private delegate void WinEventDelegate(IntPtr h, uint e, IntPtr w, int o, int c, uint t, uint m);

    [StructLayout(LayoutKind.Sequential)] private struct POINT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] private struct RECT { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] private struct MONITORINFO { public int cbSize; public RECT rcMonitor, rcWork; public uint dwFlags; }

    [DllImport("user32.dll")] private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);
    [DllImport("user32.dll")] private static extern bool UnhookWindowsHookEx(IntPtr hhk);
    [DllImport("user32.dll")] private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr GetModuleHandle(string? lpModuleName);
    [DllImport("user32.dll")] private static extern IntPtr WindowFromPoint(POINT point);
    [DllImport("user32.dll")] private static extern IntPtr GetAncestor(IntPtr hwnd, uint gaFlags);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr FindWindowEx(IntPtr parent, IntPtr childAfter, string lpszClass, string? lpszWindow);
    [DllImport("user32.dll")] private static extern bool IsWindow(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);
    [DllImport("kernel32.dll")] private static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] private static extern IntPtr SetThreadDpiAwarenessContext(IntPtr dpiContext);
    [DllImport("user32.dll")] private static extern IntPtr SetWinEventHook(uint eventMin, uint eventMax, IntPtr hmodWinEventProc, WinEventDelegate lpfnWinEventProc, uint idProcess, uint idThread, uint dwFlags);
    [DllImport("user32.dll")] private static extern bool UnhookWinEvent(IntPtr hWinEventHook);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetClassName(IntPtr hWnd, System.Text.StringBuilder lpClassName, int nMaxCount);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hWnd);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern int GetWindowText(IntPtr hWnd, System.Text.StringBuilder lpString, int nMaxCount);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)] private static extern IntPtr GetWindowLongPtrNative64(IntPtr hWnd, int nIndex);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)] private static extern IntPtr SetWindowLongPtrNative64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongW", SetLastError = true)] private static extern int GetWindowLongNative32(IntPtr hWnd, int nIndex);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongW", SetLastError = true)] private static extern int SetWindowLongNative32(IntPtr hWnd, int nIndex, int dwNewLong);

    private static IntPtr GetWindowLongPtr(IntPtr h, int i) => IntPtr.Size == 8 ? GetWindowLongPtrNative64(h, i) : new IntPtr(GetWindowLongNative32(h, i));
    private static IntPtr SetWindowLongPtr(IntPtr h, int i, IntPtr v) => IntPtr.Size == 8 ? SetWindowLongPtrNative64(h, i, v) : new IntPtr(SetWindowLongNative32(h, i, v.ToInt32()));

    private static void Log(string msg) => Debug.WriteLine(msg);

    public SystemCalendarInterceptor(Dispatcher dispatcher) => _dispatcher = dispatcher;

    public void Start(Action showPopupCallback, Func<bool>? hideIfVisible = null)
    {
        _showPopupCallback = showPopupCallback;
        _hideIfVisible = hideIfVisible;

        _clockTimer = new System.Threading.Timer(_ => RefreshXamlClockRects(), null, 0, System.Threading.Timeout.Infinite);
        _mouseProc = MouseProc;
        _mouseHook = SetWindowsHookEx(WH_MOUSE_LL, _mouseProc, GetModuleHandle(null), 0);
        Log(_mouseHook != IntPtr.Zero ? "WinCal: ✓ clock hook installed" : "WinCal: ✗ mouse hook failed");

        _gcHandle = GCHandle.Alloc(new WinEventDelegate(WinEventProc));
        _hook = SetWinEventHook(EVENT_OBJECT_SHOW, EVENT_MAX, IntPtr.Zero, (WinEventDelegate)_gcHandle.Target!, 0, 0, WINEVENT_OUTOFCONTEXT);
        Log(_hook != IntPtr.Zero ? "WinCal: ✓ interceptor started" : "WinCal: ✗ WinEvent hook failed");
    }

    // ── mouse hook ──
    private IntPtr MouseProc(int nCode, IntPtr wParam, IntPtr lParam)
    {
        try
        {
            if (nCode >= 0)
            {
                var msg = wParam.ToInt32();
                var pt = new POINT { X = Marshal.ReadInt32(lParam, 0), Y = Marshal.ReadInt32(lParam, 4) };

                if (msg == WM_LBUTTONDOWN)
                {
                    var prev = SetThreadDpiAwarenessContext(PerMonitorAwareV2);
                    try { _swallowedDown = IsOnClock(pt); }
                    finally { SetThreadDpiAwarenessContext(prev); }
                    if (_swallowedDown) return (IntPtr)1;
                    CloseIfClickedOutside(pt);
                }
                else if (msg is WM_RBUTTONDOWN or WM_MBUTTONDOWN)
                    CloseIfClickedOutside(pt);
                else if (msg == WM_LBUTTONUP && _swallowedDown)
                {
                    _swallowedDown = false;
                    _dispatcher.BeginInvoke(new Action(TogglePopup));
                    return (IntPtr)1;
                }
            }
        }
        catch (Exception ex) { Log($"WinCal: MouseProc: {ex.Message}"); }
        return CallNextHookEx(_mouseHook, nCode, wParam, lParam);
    }

    private void CloseIfClickedOutside(POINT pt)
    {
        var prev = SetThreadDpiAwarenessContext(PerMonitorAwareV2);
        IntPtr target;
        try { target = WindowFromPoint(pt); }
        finally { SetThreadDpiAwarenessContext(prev); }

        GetWindowThreadProcessId(target, out var pid);
        if (pid == (uint)Environment.ProcessId) return;

        _dispatcher.BeginInvoke(new Action(() =>
        {
            if (_disposed) return;
            _hideIfVisible?.Invoke();
            foreach (var p in _panels) if (p.IsVisible) p.Hide();
        }));
    }

    // ── panel toggle ──
    private void TogglePopup()
    {
        if (_hideIfVisible?.Invoke() == true) return;

        var open = _panels.FindAll(w => w.IsVisible);
        if (open.Count > 0) { foreach (var p in open) p.Hide(); return; }

        ShowPanel();
    }

    private void ShowPanel()
    {
        var app = Application.Current;
        var before = new HashSet<Window>();
        if (app != null) foreach (Window w in app.Windows) if (w.IsVisible) before.Add(w);

        _showPopupCallback?.Invoke();

        _dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
        {
            if (app == null) return;

            var opened = new List<Window>();
            foreach (Window w in app.Windows) if (w.IsVisible && !before.Contains(w)) opened.Add(w);
            if (opened.Count > 0) { _panels.Clear(); _panels.AddRange(opened); }

            foreach (var p in _panels)
            {
                if (!p.IsVisible) continue;
                MakeNonActivating(p);
                CloseOnFocusLoss(p);
            }
        }));
    }

    private static void MakeNonActivating(Window panel)
    {
        panel.ShowActivated = false;
        var h = new WindowInteropHelper(panel).Handle;
        if (h == IntPtr.Zero) return;
        var ex = GetWindowLongPtr(h, GWL_EXSTYLE);
        ex |= (IntPtr)(WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW);
        ex &= ~(IntPtr)WS_EX_APPWINDOW;
        SetWindowLongPtr(h, GWL_EXSTYLE, ex);
    }

    private void CloseOnFocusLoss(Window panel)
    {
        if (!_watched.Add(panel)) return;
        panel.Deactivated += (s, _) =>
        {
            if (_disposed || s is not Window p) return;
            _dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
            {
                if (!p.IsVisible || p.IsActive) return;
                foreach (Window owned in p.OwnedWindows) if (owned.IsVisible) return;
                p.Hide();
            }));
        };
        panel.Closed += (_, _) => _watched.Remove(panel);
    }

    // ── clock hit-testing ──
    private bool IsOnClock(POINT pt)
    {
        var root = GetAncestor(WindowFromPoint(pt), GA_ROOT);
        var sb = new System.Text.StringBuilder(64);
        GetClassName(root, sb, sb.Capacity);
        var cls = sb.ToString();
        if (cls != "Shell_TrayWnd" && cls != "Shell_SecondaryTrayWnd") return false;

        var clock = cls == "Shell_TrayWnd"
            ? FindWindowEx(FindWindowEx(root, IntPtr.Zero, "TrayNotifyWnd", null), IntPtr.Zero, "TrayClockWClass", null)
            : FindWindowEx(root, IntPtr.Zero, "ClockButton", null);

        if (clock != IntPtr.Zero && IsWindowVisible(clock) && GetWindowRect(clock, out var r))
            return Contains(r, pt);

        foreach (var rect in _xamlClockRects) if (Contains(rect, pt)) return true;
        return false;
    }

    private static bool Contains(RECT r, POINT p) => p.X >= r.Left && p.X < r.Right && p.Y >= r.Top && p.Y < r.Bottom;

    private void RefreshXamlClockRects()
    {
        var prev = SetThreadDpiAwarenessContext(PerMonitorAwareV2);
        try
        {
            var rects = new List<RECT>();
            foreach (var trayClass in new[] { "Shell_TrayWnd", "Shell_SecondaryTrayWnd" })
            {
                var tray = IntPtr.Zero;
                while ((tray = FindWindowEx(IntPtr.Zero, tray, trayClass, null)) != IntPtr.Zero)
                {
                    var buttons = AutomationElement.FromHandle(tray).FindAll(TreeScope.Descendants,
                        new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Button));
                    foreach (AutomationElement b in buttons)
                    {
                        var i = b.Current;
                        if (!i.ClassName.StartsWith("SystemTray.OmniButton", StringComparison.Ordinal)) continue;
                        var now = DateTime.Now;
                        if (!i.Name.Contains(now.ToString("yyyy")) && !i.Name.Contains(now.ToString("t"))) continue;
                        var br = i.BoundingRectangle;
                        if (!br.IsEmpty) rects.Add(new RECT { Left = (int)br.Left, Top = (int)br.Top, Right = (int)br.Right, Bottom = (int)br.Bottom });
                    }
                }
            }
            _xamlClockRects = rects.ToArray();
        }
        catch (Exception ex) { Log($"WinCal: clock lookup: {ex.Message}"); }
        finally
        {
            SetThreadDpiAwarenessContext(prev);
            try { _clockTimer?.Change(3000, System.Threading.Timeout.Infinite); } catch (ObjectDisposedException) { }
        }
    }

    // ── WinEvent backup ──
    private void WinEventProc(IntPtr h, uint eventType, IntPtr hwnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime)
    {
        try
        {
            if (idObject != 0 || hwnd == IntPtr.Zero) return;
            if (eventType is not (0x8002 or 0x8001 or 0x8018 or 0x800A or 0x800C)) return;
            if (!IsSystemCalendarWindow(hwnd)) return;

            var now = DateTime.UtcNow;
            if (now - _lastInterceptTime < InterceptCooldown) { ShowWindow(hwnd, SW_HIDE); return; }
            _lastInterceptTime = now;

            ShowWindow(hwnd, SW_HIDE);
            lock (_hiddenWindows) _hiddenWindows.Add(hwnd);
            _dispatcher.BeginInvoke(new Action(TogglePopup));
        }
        catch (Exception ex) { Debug.WriteLine($"WinCal: WinEventProc: {ex.Message}"); }
    }

    private static bool IsSystemCalendarWindow(IntPtr hwnd)
    {
        GetWindowThreadProcessId(hwnd, out uint pid);
        try
        {
            if (!string.Equals(Process.GetProcessById((int)pid).ProcessName, "ShellExperienceHost", StringComparison.OrdinalIgnoreCase)) return false;
        }
        catch { return false; }

        var cls = new System.Text.StringBuilder(256);
        GetClassName(hwnd, cls, 256);
        if (!cls.ToString().StartsWith("Windows.UI.Core.CoreWindow", StringComparison.OrdinalIgnoreCase)) return false;

        var title = new System.Text.StringBuilder(256);
        GetWindowText(hwnd, title, 256);
        return CalendarTitles.Contains(title.ToString().Trim());
    }

    public void RestoreHiddenWindows()
    {
        lock (_hiddenWindows)
        {
            foreach (var h in _hiddenWindows) try { ShowWindow(h, SW_SHOW); } catch { }
            _hiddenWindows.Clear();
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        if (_mouseHook != IntPtr.Zero) { UnhookWindowsHookEx(_mouseHook); _mouseHook = IntPtr.Zero; }
        _clockTimer?.Dispose();
        RestoreHiddenWindows();
        if (_hook != IntPtr.Zero) { UnhookWinEvent(_hook); _hook = IntPtr.Zero; }
        if (_gcHandle.IsAllocated) _gcHandle.Free();
    }
}
