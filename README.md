# Desk Reminder

A lightweight Windows system tray utility that reminds you to alternate between sitting and standing at your desk, to encourage movement and improve health.

## Features

- **Windows toast notifications** with "Done" and "Snooze 5 min" action buttons
- **Configurable active hours** — reminders only fire during your workday (e.g. 8 AM – 5 PM)
- **Configurable intervals** — set how long to sit and how long to stand independently
- **Live tray status** — right-click the tray icon to see how long you've been in the current position and exactly when the next reminder will fire
- **Pause until tomorrow** — suppress all reminders for the rest of the day with one click
- **Start with Windows** — optional auto-start via the Windows registry

## Requirements

- Windows 10 version 1803 (build 17763) or later
- [.NET 10 runtime](https://dotnet.microsoft.com/download/dotnet/10.0) (or use the self-contained publish option below)

## Getting Started

### Run from source

```bash
git clone <repo-url>
cd windows-desk-reminder
dotnet run --project src/DeskReminder.csproj
```

The app will appear in your system tray. Right-click the icon to access the menu.

### Publish as a self-contained executable

```bash
dotnet publish src/DeskReminder.csproj -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -o publish/
```

This produces a single `publish/DeskReminder.exe` with no external dependencies. Place it anywhere and run it directly.

> **Note:** Windows SmartScreen may warn on first launch of an unsigned binary. Click **More info → Run anyway** to bypass it.

## Usage

| Action | Result |
|---|---|
| Right-click tray icon | Opens the context menu with current status |
| Double-click tray icon | Opens the Settings dialog |
| **Done** button on toast | Confirms the position switch; resets the countdown |
| **Snooze 5 min** on toast | Delays the next reminder by 5 minutes |
| Pause until tomorrow | Suppresses all reminders for the rest of the day |

### Tray menu status

The menu shows two lines:

```
Sitting                                   ← current state (bold)
42m elapsed  ·  Stand in 18m (at 2:30 PM) ← detail, refreshed on open/hover
```

Outside active hours it shows the configured active window instead.

## Configuration

Open Settings (double-click the tray icon) to configure:

| Setting | Default | Description |
|---|---|---|
| Active start | 8:00 AM | Reminders won't fire before this time |
| Active end | 5:00 PM | Reminders won't fire after this time |
| Sitting interval | 60 min | How long before a "stand up" reminder |
| Standing interval | 30 min | How long before a "sit down" reminder |
| Start with Windows | On | Register in `HKCU\...\Run` for auto-start |

Settings are saved to `%AppData%\DeskReminder\settings.json`.

## Project Structure

```
.
├── src/
│   ├── DeskReminder.csproj
│   ├── Program.cs                   # Entry point, single-instance mutex
│   ├── TrayApplicationContext.cs    # System tray icon, context menu
│   ├── Models/
│   │   ├── AppSettings.cs           # Settings model + JSON persistence
│   │   └── DeskState.cs             # Sitting / Standing enum
│   ├── Services/
│   │   ├── DeskStateService.cs      # Timer, state tracking, snooze logic
│   │   ├── NotificationService.cs   # Windows toast notifications
│   │   └── StartupService.cs        # Windows Registry auto-start
│   ├── Forms/
│   │   └── SettingsForm.cs          # Settings dialog
│   └── Resources/
│       └── desk.ico                 # Tray icon
└── README.md
```

## Tech Stack

- **C# / .NET 10** — `net10.0-windows10.0.17763.0`
- **WinForms** — headless `ApplicationContext` (system tray only, no main window)
- **Microsoft.Toolkit.Uwp.Notifications** — Windows toast notification builder
