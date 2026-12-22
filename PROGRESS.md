# WinCal Development Progress

> Last updated: 2026-05-07

## Overall Progress: MVP + Settings UI Complete ✅

---

## Completed Features

### System Tray
- [x] Dynamically generated tray icon showing today's date number
- [x] Left-click toggles the calendar panel open/closed
- [x] Right-click menu (Settings, Exit)
- [x] Panel positioned near the bottom-right corner of the taskbar

### System Calendar Interception (⭐ New feature 2026-05-07)
- [x] Listen for window show events from the `ShellExperienceHost` process (`SetWinEventHook`)
- [x] When the bottom-right system calendar / notification center pops up, immediately hide it and replace it with the WinCal panel
- [x] Debounce mechanism (500 ms cooldown) to avoid repeated triggers
- [x] Multi-monitor support (`MonitorFromWindow` to get the work area of the monitor the window is on)
- [x] Automatically restore hidden system calendar windows on exit
- [x] Focus-loss detection for the popup window (timer polling + foreground window change check)

### Month Calendar View
- [x] Month grid display (6 rows × 7 columns)
- [x] Month navigation (previous / next month)
- [x] Today highlighted with a blue circle
- [x] Dates outside the current month shown in gray
- [x] Lunar calendar display (below each cell)
- [x] Customizable week start day (currently defaults to Sunday)

### Event Display
- [x] Colored dot marker at the bottom of dates that have events
- [x] Dot color matches the source calendar's color
- [x] Upcoming events list (below the panel, separated by a divider)
- [x] Fixed-height event list, scrolls when overflowing
- [x] Event list area auto-hidden when there are no events
- [x] Colored bar on the left of each event item
- [x] Event item shows title + time summary

### Event Details
- [x] Hovering over an event item pops up a detail overlay on the left of the panel
- [x] Details show: title, time, location, calendar source, description
- [x] Detail window bottom aligned with the main panel bottom
- [x] Detail closes automatically when the mouse leaves

### Panel Experience
- [x] Rounded window (12 px), fully transparent outside the rounded corners
- [x] `ClipToBounds` prevents content from overflowing the rounded corners
- [x] Auto-close on focus loss
- [x] Rounded hover highlight background on event items (does not cover the panel's rounded corners)

### Themes
- [x] Light theme resource dictionary
- [x] Dark theme resource dictionary
- [x] Automatically follows the system theme (listens to registry `AppsUseLightTheme`)

### Settings UI (⭐ New feature 2026-05-05 ~ 05-06)
- [x] Settings window UI (independent top-level window)
- [x] UI color theme (Dark / Light / Follow system)
- [x] UI font size (5 levels)
- [x] Launch at startup toggle
- [x] Calendar data source configuration (System mailbox / remote .ics URL)
- [x] Week start day (Sunday / Monday)
- [x] Upcoming events display range (1 / 3 / 7 days)
- [x] Lunar calendar display toggle
- [x] .ics refresh interval (15 minutes / 30 minutes / 1 hour)
- [x] Toggle for the time/date header at the top of the main panel
- [x] Time display format (12-hour / 24-hour / Follow system)
- [x] Settings persistence (JSON file `%LOCALAPPDATA%/WinCal/settings.json`)

### Data Services
- [x] Calendar service interface (`ICalendarService`)
- [x] Mock data service (`MockCalendarService`, for debugging)
- [x] .ics remote calendar service (`IcsCalendarService`, parses with Ical.Net)
- [x] Aggregating calendar service (`AggregateCalendarService`, merges multiple data sources)
- [x] Empty calendar service (`EmptyCalendarService`, default service when there is no data source)
- [x] Windows Calendar API integration (`WindowsCalendarService`, requires Windows SDK, not yet enabled)

### Helpers
- [x] Window positioning (`WindowPositionHelper`)
- [x] Startup registry operations (`StartupHelper`)
- [x] Dynamic tray icon generation (`TrayIconGenerator`)
- [x] Lunar calendar calculation (`LunarCalendarHelper`)
- [x] System theme monitoring (`ThemeHelper`)
- [x] System calendar interceptor (`SystemCalendarInterceptor`)

### Build and Publish
- [x] `publish.bat` one-click publish script
- [x] `build.bat` development build script
- [x] Self-contained + SingleFile publish configuration
- [x] Removed `PublishTrimmed` (.NET 8 SDK does not support Trim for WPF, and it breaks the `SetWinEventHook` callback)

---

## Completed File List

| File | Description |
|------|------|
| `WinCal.csproj` | Project configuration |
| `App.xaml` | Application entry, tray resources, theme references |
| `App.xaml.cs` | Tray initialization, popup toggling, interceptor integration |
| `Core/Models/CalendarEvent.cs` | Event data model |
| `Core/Models/CalendarDay.cs` | Date data model |
| `Core/Models/CalendarAccountInfo.cs` | Calendar account info model |
| `Core/Services/ICalendarService.cs` | Calendar service interface |
| `Core/Services/WindowsCalendarService.cs` | Windows Calendar API (requires WinRT, not yet enabled) |
| `Core/Services/MockCalendarService.cs` | Mock data service |
| `Core/Services/IcsCalendarService.cs` | .ics remote calendar service |
| `Core/Services/AggregateCalendarService.cs` | Multi-source aggregation service |
| `Core/Services/EmptyCalendarService.cs` | Empty calendar service |
| `Core/Services/AppSettings.cs` | Settings persistence (JSON) |
| `Core/Helpers/WindowPositionHelper.cs` | Window positioning |
| `Core/Helpers/StartupHelper.cs` | Launch at startup |
| `Core/Helpers/TrayIconGenerator.cs` | Tray icon generation |
| `Core/Helpers/LunarCalendarHelper.cs` | Lunar calendar calculation |
| `Core/Helpers/ThemeHelper.cs` | System theme monitoring and switching |
| `Core/Helpers/SystemCalendarInterceptor.cs` | System calendar interceptor (⭐ New) |
| `ViewModels/CalendarViewModel.cs` | Calendar ViewModel |
| `ViewModels/EventListViewModel.cs` | Event list ViewModel |
| `Views/PopupWindow.xaml` / `.cs` | Main calendar popup window |
| `Views/SettingsWindow.xaml` / `.cs` | Settings window |
| `Views/EventDetailWindow.xaml` / `.cs` | Event detail overlay window |
| `Views/Controls/MonthCalendar.xaml` / `.cs` | Month calendar control |
| `Views/Controls/DayCell.xaml` / `.cs` | Date cell control |
| `Views/Controls/EventItem.xaml` / `.cs` | Event item control |
| `Views/Controls/EventDetailPopup.xaml` / `.cs` | Event detail popup control (deprecated, replaced by `EventDetailWindow`) |
| `Views/Themes/Light.xaml` | Light theme |
| `Views/Themes/Dark.xaml` | Dark theme |
| `publish.bat` | Publish script |
| `build.bat` | Build script |

---

## Items to Improve

### Build and publish commands (memo)

Development debug build (no pause):
```bat
build_nopause.bat
:: Actual command: "C:\Program Files\dotnet\dotnet.exe" build -c Debug
```

Development debug build (pause to view output):
```bat
build.bat
:: Actual command: "C:\Program Files\dotnet\dotnet.exe" build
```

Publish Release single file:
```bat
publish.bat
:: Actual command: dotnet publish WinCal.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -o ./dist
:: Note: PublishTrimmed has been removed (.NET 8 does not support Trim for WPF, and it breaks the SetWinEventHook callback)
:: Output: ./dist/WinCal.exe (single file, no .NET runtime required)
```

> ⚠️ `dotnet` must be invoked by full path `"C:\Program Files\dotnet\dotnet.exe"` — in some terminal environments `dotnet` is not found on the PATH.

---

### Upcoming-events display logic after clicking a date

**Core entry point**: `CalendarViewModel.SelectDate(DateTime date)`

**Flow**:
1. User clicks a day in the calendar grid → `DayCell` raises `SelectDate`
2. `CalendarViewModel.SelectDate()` updates `SelectedDate` and computes `SelectedDayIndex` (the selected cell's position in the grid)
3. Calls `UpdateUpcomingEventsFromDateAsync(date)` to refresh the event list:
   - Starting from the selected date, looks ahead `UpcomingDays` days (default 3, configurable to 1/3/7 in settings)
   - Calls `_calendarService.GetEventsAsync(fromDate, endDate)` to fetch events
   - Sorts by start time, displays at most 100 entries
   - Results written to the `UpcomingEvents` ObservableCollection → UI refreshes automatically
4. Month navigation (previous / next month) does **not** change `SelectedDate`, so the event list stays unchanged

**Key points**:
- The event query range is `[selected date, selected date + UpcomingDays)`, independent of the currently displayed month
- `UpcomingDays` is loaded from `AppSettings`, default 3
- On first popup, the panel calls `RefreshDataAsync()` → `GenerateUpcomingEvents()`, based on `SelectedDate` (default today)
- On month switch, `RefreshDataAsync()` also calls `GenerateUpcomingEvents()` again, based on the current `SelectedDate`

---

### Bug Fix Records

#### 2026-05-07 Fix for duplicate ICS lunar-calendar holiday entries

**Problem**: A lunar-calendar holiday (e.g. "Dragon Boat Festival") showed up as two events on the same day — "Dragon Boat Festival" and "Dragon Boat Festival (holiday)" — causing duplicates in the event list.

**Root cause**: In the ICS file the same holiday is defined by two VEVENTs:
- `DTSTART;VALUE=DATE:20250531` → Dragon Boat Festival (single day)
- `DTSTART;VALUE=DATE:20250531 / DTEND;VALUE=DATE:20250602` → Dragon Boat Festival (holiday, 3-day break)

The two titles share the same prefix ("Dragon Boat Festival"), so after `GetOccurrences` expands them, two Occurrences land on the same day.

**Fix**: Added deduplication logic in `IcsCalendarService.GetEventsAsync()`:
- For events on the same day with the same title prefix (the part before the first `（` or `(`), keep only the **longest-spanning** version (the latest EndTime)
- Result: the user only sees "Dragon Boat Festival (holiday) (May 31 – Jun 2)", with no duplicate

#### 2026-05-07 Fix for inverted all-day event dates in EventItem

**Problem**: For all-day events without DTEND (e.g. a single-day "Dragon Boat Festival"), `EndTime` equals `StartTime`, and `AddDays(-1)` in `EventItem` produced `endDate < startDate`, causing a broken display.

**Root cause**: `EventItem.xaml.cs` unconditionally applied `endDate.AddDays(-1)` to all-day events (assuming End is the next day), but for single-day events (Start == End) this inverts the range.

**Fix**: Added a guard in `EventItem.xaml.cs`:
```csharp
if (endDate < startDate) endDate = startDate;
```

#### 2026-05-07 Fix for missing event dots on single-day all-day events

**Problem**: Some ICS holidays (single-day holidays such as Dragon Boat Festival and Mid-Autumn Festival) showed no event dot in the calendar cell, even though the event appeared correctly in the event list.

**Root cause**:
1. For some ICS events `DTEND == DTSTART` (e.g. `DTSTART;VALUE=DATE:20250531, DTEND;VALUE=DATE:20250531`), so after parsing `EndTime == StartTime`
2. In `CalendarViewModel.GenerateCalendarGrid()`, the all-day event match condition is `date >= Start && date < End`; when `End.Date == Start.Date`, the condition `date < End.Date` is always false, so the event matches no date

**Fix** (three layers of defense):

① `IcsCalendarService.ConvertOccurrence()`: when an all-day event has `EndTime <= StartTime`, automatically correct it to `EndTime = StartTime + 1 day`:
```csharp
if (isAllDay && endTime.Date <= startTime.Date)
    endTime = startTime.AddDays(1);
```

② `CalendarViewModel.GenerateCalendarGrid()`: added a defensive check to the match logic:
```csharp
date.Date < (e.EndTime.Date > e.StartTime.Date ? e.EndTime.Date : e.StartTime.Date.AddDays(1))
```

③ Even though `IcsCalendarService` already corrects EndTime, the ViewModel layer still keeps a fallback so other data sources (such as `MockCalendarService`) cannot hit this problem either.

#### 2026-05-07 Support for multiple dots per calendar cell (up to 3)

**Problem**: Originally each day showed only one event dot, so multiple events from different sources on the same day could not be distinguished.

**Fix**:
1. `DayCell.xaml`: replaced the single `Ellipse(EventDot)` with a `StackPanel(EventDots)` containing `Dot1/Dot2/Dot3`
2. `DayCell.xaml.cs`: deduplicate by event color and show up to 3 dots of different colors, one per calendar source
3. Dot size 4×4, spacing 2 px, centered at the bottom of the date cell

---

### 🔧 Right-click on the system clock to open the WinCal menu (not implemented for now)

**Reason**: The Win11 taskbar was rewritten in XAML, so the clock window class name differs from Win10 and `WindowFromPoint` is hard to use. A global mouse hook `WH_MOUSE_LL` carries performance risk (a lagging callback stalls the mouse), so the cost/benefit is poor.

### ✅ Upcoming-events load latency optimization (completed 2026-05-07)

**Problem**: When the panel pops up, the upcoming events list had to wait for the ICS file network download + parsing before displaying, leaving the event list area blank in the meantime.

**Approach**: Disk cache (`IcsCalendarService`)

**Load priority**: memory cache (milliseconds) → disk cache (milliseconds) → network download (seconds)

**Core changes**:
1. `EnsureCacheAsync()` split into a three-tier load strategy:
   - Memory cache valid → return immediately
   - Memory empty → load from disk (`%LOCALAPPDATA%/WinCal/cache/{url_hash}.ics`)
   - Data exists but expired → refresh asynchronously in the background (does not block the UI)
   - No cache at all → synchronous network download (first launch only)
2. Added `LoadFromDiskCacheAsync()`: reads the previously cached ICS content from a local file
3. Added `RefreshFromNetworkAsync()`: network download + write to disk cache at the same time
4. `ForceRefreshAsync()`: skips all caches and refreshes directly from the network

**Result**: After the app has started once (not first launch), the event list appears instantly when the panel pops up, and updates silently in the background at the refresh interval (default 30 minutes).

---

## Development Log

### 2026-05-07

**System calendar interceptor development and debugging**

1. **Added `SystemCalendarInterceptor`**: uses `SetWinEventHook` to listen for window events of the `ShellExperienceHost` process
2. **Fixed static constructor `IndexOutOfRangeException`**: `EventTypeNames` dictionary initialization position
3. **Fixed EventTypeNames lookup key mismatch**: event type hex values did not match the dictionary keys
4. **Fixed multi-monitor positioning**: use `MonitorFromWindow` instead of `SystemParameters.WorkArea` to correctly get the monitor the window is on
5. **Fixed repeated triggering**: added a 500 ms cooldown debounce
6. **Fixed `App.xaml.cs` call logic**: the interceptor uses `ShowPopup` instead of `TogglePopup`, avoiding accidentally closing an already-visible panel
7. **Fixed window visibility check blocking UNCLOAK events**: removed the `IsWindowVisible` pre-check
8. **Fixed popup focus-loss detection**: switched to timer polling, recording the foreground window handle at popup time and closing the panel only when the foreground changes to a new window (this fixed the case where a window popped up via the interceptor could not obtain foreground focus, so `OnDeactivated` never fired)
9. **Fixed system calendar restoration on exit**: ensure `Dispose` restores all hidden system windows
10. **Fixed the panel not showing in the dist release build**: removed `PublishTrimmed` — .NET 8 SDK does not support Trim for WPF, and Trim breaks the `SetWinEventHook` callback delegate
11. **Fixed duplicate ICS lunar-calendar holiday entries**: added deduplication in `IcsCalendarService` — for events on the same day with the same title prefix, keep only the longest-spanning version
12. **Fixed inverted all-day event dates in EventItem**: added `if (endDate < startDate) endDate = startDate;` in `EventItem.xaml.cs`
13. **Fixed missing calendar-cell dots for single-day all-day events**: three-layer defense in `IcsCalendarService` + `CalendarViewModel` for the EndTime == StartTime match failure
14. **Multi-dot support for calendar cells**: `DayCell` control changed from a single dot to up to 3 colored dots, deduplicated by event color

### 2026-05-05 ~ 05-06

**Settings UI development**

1. Implemented the complete settings window UI and logic
2. Implemented all 11 settings features
3. Implemented the .ics remote calendar service
4. Implemented multi-source aggregation
5. Implemented automatic system theme following
6. Implemented settings persistence to a JSON file

### 2026-05-04 and earlier

**MVP development**

1. Completed the basic features: system tray, month calendar view, event display, event details, panel experience, themes
2. Completed the WPF project setup and base architecture
