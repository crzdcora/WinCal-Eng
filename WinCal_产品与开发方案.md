# WinCal — Windows Menu Bar Calendar

> A lightweight, elegant Windows 11 taskbar calendar tool, inspired by Itsycal on macOS.

---

## Table of Contents

1. [Product Overview](#1-product-overview)
2. [Feature Planning](#2-feature-planning)
3. [Technology Selection](#3-technology-selection)
4. [Project Structure](#4-project-structure)
5. [Core Module Design](#5-core-module-design)
6. [UI Design Specification](#6-ui-design-specification)
7. [Development Phase Plan](#7-development-phase-plan)
8. [Release Plan](#8-release-plan)
9. [Code Size and Effort Estimate](#9-code-size-and-effort-estimate)
10. [Dependencies and Environment](#10-dependencies-and-environment)

---

## 1. Product Overview

### 1.1 Product Positioning

WinCal is a calendar widget that runs in the Windows 11 system tray. When the user clicks the time/date area on the right side of the taskbar, a lightweight calendar panel pops up showing upcoming schedule events, aiming to fill the gap left by the Windows native calendar experience.

### 1.2 Core Value

- **Zero intrusion**: lives in the tray, takes no taskbar space, does not affect other windows
- **One-click access**: a single click pops up the calendar; clicking again or losing focus collapses it
- **Events visible**: shows upcoming events directly in the calendar panel, no need to open a full calendar app
- **Lightweight and native**: Self-contained single-file release, 25–40 MB, no runtime installation required

### 1.3 Target Users

- Knowledge workers who frequently check dates and schedules
- Users dissatisfied with the Windows native calendar experience
- Users of Outlook / Windows Calendar

---

## 2. Feature Planning

### 2.1 MVP Features (must be implemented in the first version)

| Feature | Description |
|------|------|
| System tray icon | Shows the current date/time/weekday as the tray icon |
| Calendar popup panel | Clicking the tray icon pops up the month calendar view |
| Month navigation | Supports previous / next month switching |
| Today highlight | Today's date specially marked |
| Event dot marker | A small dot at the bottom of dates that have events |
| Upcoming events list | Lists events for the next N days below the panel, configurable |
| Panel auto-positioning | The popup sits near the bottom-right of the taskbar, not exceeding screen bounds |
| Auto-close on focus loss | Clicking outside the panel collapses it automatically |
| Launch at startup | Writes to the registry to start on boot, configurable |

### 2.2 Advanced Features

| Feature | Priority |
|------|--------|
| Integrate the Windows Calendar API | High |
| Integrate Outlook calendar | High |
| Dark / light theme auto-follows the system | High |
| Click an event to jump to the corresponding calendar app | High |
| Custom week start day (Sunday / Monday) | High |
| Adaptive system DPI scaling | High |
| Lunar calendar display | High |

Not doing for now
| Multi-monitor support | Low |

---

## 3. Technology Selection

### 3.1 Core Tech Stack

| Layer | Technology | Rationale |
|------|------|---------|
| Language | C# 12 | Type-safe, most complete Windows API support |
| UI framework | WPF (.NET 8) | Vector rendering, custom control support, strong animation |
| System tray | Hardcodet.NotifyIcon.Wpf | WPF's native NotifyIcon is limited; this library fills the gap |
| Calendar data | Windows.ApplicationModel.Appointments (via CsWinRT) | Reads the system calendar, supports Outlook / iCloud accounts; CsWinRT is 10+ MB lighter than WindowsAppSDK |
| Lunar calendar | System.Globalization.ChineseLunisolarCalendar | Built into .NET, no extra dependency |
| Release method | Self-contained + SingleFile + Trim | Single file, no runtime install, 25–40 MB |
| IDE | Visual Studio 2022 / VS Code + C# Dev Kit | Either works; VS2022 has the better debugging experience |

### 3.2 Key NuGet Packages

```xml
<PackageReference Include="Hardcodet.NotifyIcon.Wpf" Version="2.0.1" />
<PackageReference Include="CommunityToolkit.Mvvm" Version="8.3.0" />
<PackageReference Include="Microsoft.Windows.CsWinRT" Version="2.1.1" />
```

> **Why CsWinRT instead of WindowsAppSDK?**
> - WindowsAppSDK bundles many runtime components (WinUI, Bootstrap, Deployment, etc.), adding **10–20 MB** to the package
> - CsWinRT only provides the WinRT type projection layer; this app only needs the `AppointmentManager` API, so CsWinRT is enough
> - CsWinRT has better Trim compatibility; after `TrimMode=partial` trimming it adds only **1–3 MB**

### 3.3 Publish Configuration (.csproj)

```xml
<PropertyGroup>
  <TargetFramework>net8.0-windows10.0.19041.0</TargetFramework>
  <UseWPF>true</UseWPF>
  <UseWinRT>true</UseWinRT>
  <WindowsPackageType>None</WindowsPackageType>  <!-- Non-packaged Win32 app -->
  <PublishSingleFile>true</PublishSingleFile>
  <SelfContained>true</SelfContained>
  <RuntimeIdentifier>win-x64</RuntimeIdentifier>
  <PublishTrimmed>true</PublishTrimmed>
  <TrimMode>partial</TrimMode>  <!-- WPF does not support full Trim; use partial -->
  <EnableCompressionInSingleFile>true</EnableCompressionInSingleFile>
</PropertyGroup>

<ItemGroup>
  <!-- Keep WinRT runtime types to prevent Trim from over-trimming -->
  <TrimmerRootAssembly Include="WinRT.Runtime" />
</ItemGroup>
```

> **Key notes**:
> - `TargetFramework` uses `net8.0-windows10.0.19041.0` (the SDK version corresponding to Windows 10 1903), so CsWinRT can project WinRT APIs directly
> - `WindowsPackageType=None` marks a non-packaged Win32 app, avoiding MSIX-related dependencies
> - `UseWinRT=true` enables WinRT type projection
> - `TrimmerRootAssembly` prevents Trim from over-trimming WinRT runtime types
> - Expected package size **25–40 MB** (10–20 MB smaller than the WindowsAppSDK approach)

---

## 4. Project Structure

```
WinCal/
├── WinCal.csproj
├── App.xaml                        # Application entry, registers tray icon resources
├── App.xaml.cs
│
├── Core/                           # Business logic layer
│   ├── Models/
│   │   ├── CalendarEvent.cs        # Event data model
│   │   └── CalendarDay.cs          # Single-day data model (date + has events)
│   ├── Services/
│   │   ├── ICalendarService.cs     # Calendar service interface
│   │   ├── WindowsCalendarService.cs  # Integrates the Windows Calendar API
│   │   └── MockCalendarService.cs  # Mock data for development
│   └── Helpers/
│       ├── WindowPositionHelper.cs # Computes popup window position (DPI aware)
│       ├── StartupHelper.cs        # Registry launch-at-startup
│       ├── TrayIconGenerator.cs    # Dynamically generates tray icon with date number
│       └── LunarCalendarHelper.cs  # Lunar calendar calculation
│
├── ViewModels/                     # MVVM ViewModel layer
│   ├── CalendarViewModel.cs        # Main calendar logic (month, selected date)
│   └── EventListViewModel.cs       # Event list logic
│
├── Views/                          # UI layer
│   ├── PopupWindow.xaml            # Calendar popup window
│   ├── PopupWindow.xaml.cs
│   ├── Controls/
│   │   ├── MonthCalendar.xaml      # Month calendar control
│   │   ├── MonthCalendar.xaml.cs
│   │   ├── DayCell.xaml            # Single-day cell control
│   │   ├── DayCell.xaml.cs
│   │   ├── EventItem.xaml          # Single event item control
│   │   ├── EventItem.xaml.cs
│   │   ├── EventDetailPopup.xaml   # Event hover detail overlay
│   │   └── EventDetailPopup.xaml.cs
│   └── Themes/
│       ├── Light.xaml              # Light theme resources
│       └── Dark.xaml               # Dark theme resources
│
├── Assets/
│   └── Fonts/                      # Optional: custom fonts
│
├── Tests/                          # Unit tests
│   └── WinCal.Tests.csproj
│       ├── LunarCalendarHelperTests.cs
│       ├── CalendarViewModelTests.cs
│       └── WindowPositionHelperTests.cs
│
└── publish.bat                     # One-click publish script
```

---

## 5. Core Module Design

### 5.1 System Tray and Popup Triggering

```csharp
// App.xaml.cs - tray icon initialization
public partial class App : Application
{
    private TaskbarIcon _trayIcon;
    private PopupWindow _popup;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;

        _trayIcon = (TaskbarIcon)FindResource("TrayIcon");
        _trayIcon.LeftClickCommand = new RelayCommand(TogglePopup);

        // Dynamically generate an icon with today's date number (DPI scaling supported)
        _trayIcon.Icon = TrayIconGenerator.Generate(DateTime.Today.Day);
    }

    private void TogglePopup()
    {
        if (_popup == null || !_popup.IsVisible)
        {
            _popup = new PopupWindow();
            WindowPositionHelper.PositionNearTaskbar(_popup);
            _popup.Show();
            _popup.Activate();
        }
        else
        {
            _popup.Hide();
        }
    }
}
```

### 5.2 Popup Window Positioning (near the taskbar, DPI aware)

```csharp
// Helpers/WindowPositionHelper.cs
public static class WindowPositionHelper
{
    public static void PositionNearTaskbar(Window window)
    {
        // WPF's SystemParameters.WorkArea already handles DPI scaling
        // It returns WPF logical pixel units, no manual conversion needed
        var screen = SystemParameters.WorkArea;

        // Detect taskbar position (inferred by comparing WorkArea with screen size)
        bool taskbarOnTop = screen.Top > 0;
        bool taskbarOnRight = screen.Right < SystemParameters.PrimaryScreenWidth;
        bool taskbarOnLeft = screen.Left > 0;
        bool taskbarOnBottom = !taskbarOnTop && !taskbarOnRight && !taskbarOnLeft;

        const int margin = 8;

        if (taskbarOnBottom || taskbarOnTop)
        {
            window.Left = screen.Right - window.Width - margin;
            window.Top = taskbarOnBottom
                ? screen.Bottom - window.Height - margin
                : screen.Top + margin;
        }
        else
        {
            window.Top = screen.Bottom - window.Height - margin;
            window.Left = taskbarOnRight
                ? screen.Right - window.Width - margin
                : screen.Left + margin;
        }

        // Ensure the window does not exceed screen bounds
        window.Left = Math.Max(screen.Left, Math.Min(window.Left, screen.Right - window.Width));
        window.Top = Math.Max(screen.Top, Math.Min(window.Top, screen.Bottom - window.Height));
    }
}
```

> **DPI handling notes**:
> - WPF applications are DPI aware by default (Per-Monitor DPI Aware V2)
> - `SystemParameters.WorkArea` returns the current monitor's work area (logical pixels), already scaled
> - The monitor containing the tray icon is decided by the system, usually the primary monitor
> - For precise multi-monitor positioning, extend later via the `Screen` API

### 5.3 Calendar Data Models

```csharp
// Models/CalendarEvent.cs
public record CalendarEvent(
    string Title,
    DateTime StartTime,
    DateTime EndTime,
    bool IsAllDay,
    string CalendarName,
    string Color,          // Color of the source calendar, used for the left color bar
    string? Location,      // Event location
    string? Description    // Event detailed description
);

// Models/CalendarDay.cs
public record CalendarDay(
    DateTime Date,
    bool IsCurrentMonth,
    bool IsToday,
    bool HasEvents,
    string LunarDate,              // Lunar display text, e.g. "初五", "春节"
    List<CalendarEvent> Events
);
```

### 5.4 Windows Calendar Service (with error handling)

```csharp
// Services/WindowsCalendarService.cs
public class WindowsCalendarService : ICalendarService
{
    public async Task<List<CalendarEvent>> GetEventsAsync(DateTime start, DateTime end)
    {
        try
        {
            var store = await AppointmentManager.RequestStoreAsync(
                AppointmentStoreAccessType.AllCalendarsReadOnly);

            if (store == null)
            {
                // User denied permission or the system does not support it
                return new List<CalendarEvent>();
            }

            var options = new FindAppointmentsOptions
            {
                MaxCount = 100,
                CalendarIds = { }  // Empty means all calendars
            };

            var appointments = await store.FindAppointmentsAsync(
                start, end - start, options);

            return appointments.Select(a => new CalendarEvent(
                Title: a.Subject,
                StartTime: a.StartTime.LocalDateTime,
                EndTime: a.StartTime.LocalDateTime + a.Duration,
                IsAllDay: a.AllDay,
                CalendarName: a.CalendarId,
                Color: "#0078D4",
                Location: a.Location ?? string.Empty,
                Description: a.Details ?? string.Empty
            )).ToList();
        }
        catch (UnauthorizedAccessException)
        {
            // User denied calendar access permission
            System.Diagnostics.Debug.WriteLine("Calendar permission denied.");
            return new List<CalendarEvent>();
        }
        catch (Exception ex)
        {
            // API call failed (service unavailable, account issue, etc.), do not block the UI
            System.Diagnostics.Debug.WriteLine($"Calendar API error: {ex.Message}");
            return new List<CalendarEvent>();
        }
    }
}
```

> **Notes for non-packaged Win32 apps**:
> - On the first call to `AppointmentManager.RequestStoreAsync`, the system shows a permission prompt
> - After the user authorizes, subsequent calls do not prompt; if the user denies, `store` returns `null`
> - Permission can be re-enabled via Windows Settings → Privacy → Calendar
> - On a small number of older Windows 10 versions this API may be unavailable; check the OS version before calling

### 5.5 Auto-Close on Focus Loss

```csharp
// PopupWindow.xaml.cs
protected override void OnDeactivated(EventArgs e)
{
    base.OnDeactivated(e);
    Hide(); // Hide immediately on focus loss
}
```

### 5.6 Launch at Startup

```csharp
// Helpers/StartupHelper.cs
public static class StartupHelper
{
    private const string AppName = "WinCal";

    public static void Enable()
    {
        using var key = Registry.CurrentUser.OpenSubKey(
            @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", writable: true);
        key?.SetValue(AppName, Environment.ProcessPath!);
    }

    public static void Disable()
    {
        using var key = Registry.CurrentUser.OpenSubKey(
            @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", writable: true);
        key?.DeleteValue(AppName, throwOnMissingValue: false);
    }

    public static bool IsEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(
            @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", writable: false);
        return key?.GetValue(AppName) is not null;
    }
}
```

### 5.7 Lunar Calendar Support

Uses the built-in .NET `System.Globalization.ChineseLunisolarCalendar`, no external dependency:

```csharp
// Helpers/LunarCalendarHelper.cs
public static class LunarCalendarHelper
{
    private static readonly ChineseLunisolarCalendar _calendar = new();

    private static readonly string[] LunarMonthNames =
        { "正月", "二月", "三月", "四月", "五月", "六月",
          "七月", "八月", "九月", "十月", "冬月", "腊月" };

    private static readonly string[] LunarDayNames =
        { "初一", "初二", "初三", "初四", "初五", "初六", "初七", "初八", "初九", "初十",
          "十一", "十二", "十三", "十四", "十五", "十六", "十七", "十八", "十九", "二十",
          "廿一", "廿二", "廿三", "廿四", "廿五", "廿六", "廿七", "廿八", "廿九", "三十" };

    /// <summary>
    /// Gets the lunar display text for the specified date.
    /// Prefers important lunar festival names; on the first day of the month returns the month name;
    /// otherwise returns the day name.
    /// </summary>
    public static string GetLunarDateText(DateTime date)
    {
        try
        {
            int year = _calendar.GetYear(date);
            int month = _calendar.GetMonth(date);
            int day = _calendar.GetDayOfMonth(date);
            int leapMonth = _calendar.GetLeapMonth(year);

            // Handle leap months: month numbers after the leap month must be decremented by 1
            bool isLeapMonth = false;
            if (leapMonth > 0)
            {
                if (month == leapMonth) isLeapMonth = true;
                if (month >= leapMonth) month--;
            }

            // First day of the month shows the month name (e.g. "正月", "闰六月")
            if (day == 1)
                return (isLeapMonth ? "闰" : "") + LunarMonthNames[month - 1];

            // Other dates show the day name (e.g. "十五", "廿三")
            return LunarDayNames[day - 1];
        }
        catch
        {
            return string.Empty;
        }
    }
}
```

> **Lunar display strategy**:
> - In the calendar cell, show the lunar day in small text below the Gregorian date (e.g. "初五")
> - On the first day of each month show the month name (e.g. "正月"), making lunar months easy to identify
> - Important lunar festivals (Spring Festival, Lantern Festival, Dragon Boat Festival, Mid-Autumn Festival, etc.) can be additionally marked via a built-in festival mapping table
> - Lunar text uses `TextSecondaryColor`, 9 px, so it does not interfere with the primary information

### 5.8 Error Handling Strategy

| Scenario | Handling | User perception |
|------|---------|---------|
| Calendar permission denied | Return an empty event list; panel displays normally with no events | Event area shows "Click here to grant calendar access"; clicking opens system settings |
| Calendar API unavailable (old OS) | `AppointmentManager` call fails, caught and degraded | Panel displays the calendar normally, no event data |
| Calendar service exception | Catch the exception, return an empty list | Event area shows "No events" |
| Network-related (Exchange account sync) | Does not affect display of locally cached data | No extra prompt; event list may be incomplete |
| OS version unsupported | Check `Environment.OSVersion` at startup | Popup message stating the minimum OS requirement |

```csharp
// Services/ICalendarService.cs
public interface ICalendarService
{
    Task<List<CalendarEvent>> GetEventsAsync(DateTime start, DateTime end);
    Task<bool> IsAvailableAsync();  // Check whether the service is available
}
```

---

## 6. UI Design Specification

### 6.1 Popup Panel Dimensions

| Element | Specification |
|------|------|
| Total panel width | 320 px (logical pixels) |
| Max panel height | 480 px (event list scrolls beyond) |
| Corner radius | 12 px (consistent with Win11 system style) |
| Panel shadow | DropShadow, BlurRadius=20, Opacity=0.3 |
| Calendar cell height | 38 px (includes Gregorian date + small lunar text) |
| Lunar text | 9 px, using TextSecondaryColor |

> **DPI scaling notes**:
> - The dimensions above are logical pixels; WPF scales automatically with system DPI
> - At 150% scaling, the panel's physical width is 480 px, visually identical to 320 px at 100%
> - The tray icon needs multi-resolution versions (16×16 @100%, 24×24 @150%, 32×32 @200%); when rendered dynamically with `RenderTargetBitmap` this is handled automatically

### 6.2 Color Specification (follows the system theme)

```xml
<!-- Light.xaml -->
<Color x:Key="BackgroundColor">#FFFFFFFF</Color>
<Color x:Key="TodayAccentColor">#FF0078D4</Color>   <!-- Win11 blue -->
<Color x:Key="TextPrimaryColor">#FF1A1A1A</Color>
<Color x:Key="TextSecondaryColor">#FF767676</Color>
<Color x:Key="TextTertiaryColor">#FF999999</Color>  <!-- Auxiliary text such as lunar dates -->
<Color x:Key="SeparatorColor">#FFE5E5E5</Color>
<Color x:Key="HoverColor">#FFF3F3F3</Color>

<!-- Dark.xaml -->
<Color x:Key="BackgroundColor">#FF2D2D2D</Color>
<Color x:Key="TodayAccentColor">#FF4CC2FF</Color>
<Color x:Key="TextPrimaryColor">#FFFFFFFF</Color>
<Color x:Key="TextSecondaryColor">#FF9D9D9D</Color>
<Color x:Key="TextTertiaryColor">#FF6D6D6D</Color>
<Color x:Key="SeparatorColor">#FF404040</Color>
<Color x:Key="HoverColor">#FF383838</Color>
```

### 6.3 Calendar Cell Layout (XAML sketch)

```
┌─────────────────────────────────┐
│  < May 2025 >               [×] │  ← Month navigation bar, height 40px
├─────────────────────────────────┤
│  Sun Mon Tue Wed Thu Fri Sat    │  ← Weekday header, height 28px
├─────────────────────────────────┤
│  28  29  30   1   2   3   4    │  ← Gregorian date, centered
│  初二 初三 初四 初五 初六 初七 初八│  ← Lunar, 9px small gray text
│   5   6   7  [8]  9  10  11    │  ← [8] = today, blue circle highlight
│  初九 初十 十一 十二 十三 十四 十五│
│  12  13  14  15  16  17  18    │
│  十六 十七 十八 十九 二十 廿一 廿二│
│  19  20  21  22  23  24  25    │
│  廿三 廿四 廿五 廿六 廿七 廿八 廿九│
│  26  27  28  29  30  31   1    │
│  三十 正月 初二 初三 初四 初五 初六│  ← "正月" = month name shown on the 1st
│       ●               ●        │  ← Event dots at the bottom of dates with events
├─────────────────────────────────┤
│  Upcoming events                 │  ← Divider
│  ▎ Today  Team weekly meeting  10:00 │
│  ▎ Tomorrow  Product review    14:00 │
│  ▎ Friday  Quarterly summary   All day │
└─────────────────────────────────┘
```

### 6.4 Event Hover Detail Overlay

When the mouse hovers over an event, a detail overlay appears to the left of the event item:

```
┌──────────────────────┐
│  Team weekly meeting  │  ← Title, 14px, bold
│  📅 Today 10:00-11:00 │  ← Time
│  📍 3F Meeting Room A  │  ← Location (row hidden if no location)
│  ─────────────────── │
│  Discuss this week's   │  ← Description (max 3 lines, truncated beyond)
│  project progress,     │
│  sync blockers.        │
└──────────────────────┘
```

| Element | Specification |
|------|------|
| Overlay width | 200 px |
| Corner radius | 8 px |
| Show delay | 200 ms (avoids flicker when moving quickly across items) |
| Hide delay | 0 ms (disappears immediately when the mouse leaves) |
| Shadow | Same style as the panel shadow |
| Background | Same as the panel background color |
| Max height | 180 px (truncated beyond) |

---

## 7. Development Phase Plan

### Phase 1: Framework Setup (1–2 days)

- [ ] Create the WPF project, configure .csproj publish parameters (including CsWinRT)
- [ ] Integrate Hardcodet.NotifyIcon.Wpf, implement tray icon display
- [ ] Implement the basic popup window framework (no content; verify popup/collapse/positioning logic)
- [ ] Implement auto-close on focus loss
- [ ] Implement the dynamic tray icon (shows today's date number, multi-DPI resolution support)

### Phase 2: Calendar UI (2–3 days)

- [ ] Implement the month calendar control (pure UI, hardcoded data)
- [ ] Implement month switching (previous / next month)
- [ ] Today highlight style
- [ ] Grayed-out style for dates outside the current month
- [ ] Lunar date display (integrate LunarCalendarHelper)
- [ ] Wire in CalendarViewModel, data-driven UI

### Phase 3: Event Integration (1–2 days)

- [ ] Implement MockCalendarService (mock data for UI debugging)
- [ ] Implement WindowsCalendarService (integrate the real Windows Calendar API)
- [ ] Implement error handling and degradation (permission denied, API unavailable, etc.)
- [ ] Event dot marker rendering (dots at the bottom of dates that have events)
- [ ] Upcoming events list rendering (event name, time, color bar)
- [ ] Implement the event hover detail overlay (EventDetailPopup)

### Phase 4: Experience Polish (1–2 days)

- [ ] Dark / light theme auto-follows the system
- [ ] Launch-at-startup toggle (right-click tray menu)
- [ ] Multi-monitor taskbar positioning compatibility
- [ ] Popup animation (FadeIn, 100 ms)
- [ ] Right-click tray menu (About, Exit)

### Phase 5: Release Preparation (0.5–1 day)

- [ ] Configure Self-contained + Trim publish
- [ ] Test single-file execution (clean VM without .NET installed)
- [ ] Verify CsWinRT + Trim compatibility (ensure WinRT APIs work)
- [ ] Write the README
- [ ] Package as ZIP

---

## 8. Release Plan

### 8.1 Publish Command

```bat
:: publish.bat
dotnet publish WinCal.csproj ^
  -c Release ^
  -r win-x64 ^
  --self-contained true ^
  -p:PublishSingleFile=true ^
  -p:PublishTrimmed=true ^
  -p:TrimMode=partial ^
  -p:EnableCompressionInSingleFile=true ^
  -o ./dist
```

### 8.2 Expected Output

```
dist/
├── WinCal.exe          ← Single file, approx. 25–40 MB
└── WinCal.pdb          ← Debug symbols, can be deleted for release
```

> **Size comparison**:
> | Dependency approach | Expected size |
> |---------|---------|
> | WindowsAppSDK (original approach) | 35–55 MB |
> | CsWinRT (current approach) | 25–40 MB |
> | Reduction | **approx. 10–15 MB** |

### 8.3 Distribution Method Comparison

| Method | Pros | Cons | Use case |
|------|------|------|---------|
| Distribute the .exe directly | Simplest, unzip and run | Some antivirus false positives | Personal use, small-circle sharing |
| ZIP archive | About 40% smaller | Requires manual extraction | GitHub Release |
| MSIX installer | Microsoft-signed, no false positives, supports auto-update | Requires a developer certificate (approx. ¥800/year) | Formal release, store listing |

> **Recommendation**: distribute as ZIP, and apply for an MSIX certificate for formal release once mature.

---

## 9. Code Size and Effort Estimate

### 9.1 Code Size

| Module | File type | Estimated lines |
|------|---------|---------|
| Tray + popup trigger logic | C# | 120 lines |
| Popup window positioning and animation | C# | 80 lines |
| CalendarViewModel | C# | 150 lines |
| EventListViewModel | C# | 80 lines |
| WindowsCalendarService | C# | 120 lines |
| LunarCalendarHelper | C# | 80 lines |
| StartupHelper | C# | 50 lines |
| TrayIconGenerator | C# | 70 lines |
| PopupWindow UI | XAML | 80 lines |
| MonthCalendar control | XAML | 130 lines |
| DayCell control (including lunar display) | XAML | 80 lines |
| EventItem control | XAML | 50 lines |
| EventDetailPopup control | XAML | 60 lines |
| Theme resource dictionaries | XAML | 90 lines |
| Unit tests | C# | 150 lines |
| **Total** | | **approx. 1,300 lines** |

### 9.2 Effort (solo development)

| Phase | Working days |
|------|---------|
| Framework setup | 1–2 days |
| Calendar UI (including lunar) | 2–3 days |
| Event integration (including error handling) | 1–2 days |
| Experience polish | 1–2 days |
| Release preparation | 0.5–1 day |
| **Total** | **6–10 days** |

---

## 10. Dependencies and Environment

### 10.1 Development Environment

| Tool | Version requirement |
|------|---------|
| .NET SDK | 8.0 or later |
| Visual Studio | 2022 (recommended) or VS Code + C# Dev Kit |
| Windows | 11 (target platform; developing on the same platform recommended) |

### 10.2 Runtime Environment (user side)

| Item | Requirement |
|------|---------|
| Operating system | Windows 10 1903+ / Windows 11 |
| .NET runtime | Not required (bundled via Self-contained) |
| Permissions | Standard user permissions suffice (registry writes use the current-user hive) |
| Disk space | Approx. 50 MB |

### 10.3 Accessing the Windows Calendar API

This app uses the CsWinRT projection layer to access the `Windows.ApplicationModel.Appointments` namespace:

**Special handling for non-packaged Win32 apps**:

1. No `Package.appxmanifest` file is needed; permissions are requested at runtime in code
2. On the first call to `AppointmentManager.RequestStoreAsync`, the system automatically shows a permission dialog
3. Once the user authorizes, permission persists; subsequent calls need no re-authorization
4. Permission can be managed via **Windows Settings → Privacy & security → Calendar**

```csharp
// Check calendar availability at startup (optional, for a friendly prompt)
public static bool IsCalendarApiSupported()
{
    // Supported on Windows 10 1903 (build 18362) and above
    return Environment.OSVersion.Version >= new Version(10, 0, 18362);
}
```

---

*Document version: v1.1 | Last updated: May 2026*
