# WinminiCal — Windows Taskbar Calendar

> A lightweight, elegant Windows 11 taskbar calendar tool, inspired by Itsycal on macOS, with event list support.

## Screenshots

![miniCal](https://github.com/crzdcora/WinCal-Eng/blob/main/screenshot.jpg "App preview")

## Features

- 🗓️ **System tray calendar** — Click the taskbar clock area to pop up the month calendar panel
- 🔁 **System calendar replacement** — Automatically intercepts the native Windows calendar popup and replaces it with the WinCal panel
- 📌 **Event display** — Dates with events show colored dots; upcoming events are listed below the panel
- 🔍 **Event details** — Hover over an event item to show details on the left (title, time, location, description)
- 🌐 **ICS subscription** — Supports remote .ics calendar subscriptions (Google Calendar, Outlook, etc.)
- 🎨 **Theme following** — Dark / light theme automatically follows the system
- ⚙️ **Rich settings** — Week start day, upcoming events range, font size, time format, etc.

- 📅 **Lunar calendar display** — Shows the lunar date below each date cell.  
&nbsp;(Removed on this fork, can be re-enabled by modifying \Views\Controls\DayCell.xaml.cs at line 67)

For calendar subscriptions, see: https://yangh9.github.io/ChinaCalendar/

## Tech Stack

| Technology | Description |
|------|------|
| C# 12 + .NET 8 | Main development language and runtime |
| WPF | UI framework, vector rendering + custom controls |
| MVVM architecture | CommunityToolkit.Mvvm |
| Hardcodet.NotifyIcon.Wpf | System tray icon |
| Ical.Net | ICS calendar file parsing |
| SetWinEventHook | System calendar window interception |

## Project Structure

```
WinCal/
├── App.xaml / App.xaml.cs          # Application entry, tray icon, interceptor
├── WinCal.csproj                   # Project configuration
│
├── Core/                           # Core layer
│   ├── Models/                     #   Data models (CalendarEvent, CalendarDay)
│   ├── Services/                   #   Calendar services (ICS, aggregation, mock, settings persistence)
│   └── Helpers/                    #   Helper classes (positioning, theme, lunar calendar, interceptor, etc.)
│
├── ViewModels/                     # ViewModel layer
│   ├── CalendarViewModel.cs        #   Main calendar logic
│   └── EventListViewModel.cs       #   Event list logic
│
├── Views/                          # View layer
│   ├── PopupWindow.xaml            #   Main calendar popup window
│   ├── SettingsWindow.xaml         #   Settings window
│   ├── EventDetailWindow.xaml      #   Event detail overlay
│   ├── Controls/                   #   Custom controls (month calendar, date cell, event item)
│   └── Themes/                     #   Theme resources (Light.xaml, Dark.xaml)
│
├── publish.bat                     # One-click publish script
├── build.bat                       # Development build script (pauses to show output)
└── build_nopause.bat               # Development build script (no pause)
```

## Build and Run

### Prerequisites

- .NET 8 SDK
- Windows 10 1903+ or Windows 11
- Visual Studio 2022 or VS Code + C# Dev Kit

### Development / Debug

```bat
build.bat
```

### Publish Single File

```bat
publish.bat
```

Output: `dist/WinCal.exe` (single file, approx. 50–70 MB, no .NET runtime installation required)

## Configuration

The settings file is located at `%LOCALAPPDATA%\WinCal\settings.json` and supports:

- UI theme (Dark / Light / Follow system)
- Font size (5 levels)
- Launch at startup
- Calendar data source (System mailbox / ICS URL)
- Week start day (Sunday / Monday)
- Upcoming events range (1 / 3 / 7 days)
- ICS refresh interval (15 minutes / 30 minutes / 1 hour)
- Time display format (12-hour / 24-hour / Follow system)

- Lunar calendar display toggle  
&nbsp; (Toggle wasn't found in settings.json, so feature was commented out in source)

## Development Docs

- [Product and Development Plan](WinCal_产品与开发方案.md)
- [Development Progress Log](PROGRESS.md)


## Translation Note

The English UI strings in this fork were translated from the original Chinese source with assistance from Grok 4.5 (xAI). All functional keys, identifiers, and encoding were left unchanged; the translation was reviewed and compiled by the fork maintainer.

## License

MIT
