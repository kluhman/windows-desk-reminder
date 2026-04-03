using DeskReminder.Forms;
using DeskReminder.Models;
using DeskReminder.Services;

namespace DeskReminder;

/// <summary>
/// Headless WinForms application context. Lives in the system tray; no main window.
/// </summary>
public class TrayApplicationContext : ApplicationContext
{
    private AppSettings _settings;
    private DeskStateService _deskService;
    private readonly NotifyIcon _trayIcon;
    private readonly ContextMenuStrip _menu;

    // Menu items we need to update at runtime
    private readonly ToolStripMenuItem _statusItem;   // bold state label
    private readonly ToolStripMenuItem _detailItem;   // elapsed / next-switch detail
    private readonly ToolStripMenuItem _switchNowItem; // manual switch between sitting/standing
    private readonly ToolStripMenuItem _pauseItem;

    public TrayApplicationContext()
    {
        _settings = AppSettings.Load();

        // Ensure startup registry entry matches saved preference
        StartupService.Sync(_settings.StartWithWindows);

        // ── Desk state service ────────────────────────────────────────────
        _deskService = new DeskStateService(_settings);
        _deskService.SwitchDue += OnSwitchDue;

        // ── Notification service ──────────────────────────────────────────
        NotificationService.Initialize(_deskService);

        // ── Tray icon ─────────────────────────────────────────────────────
        _statusItem = new ToolStripMenuItem("Sitting")
        {
            Enabled = false,
            Font = new Font(SystemFonts.MenuFont!, FontStyle.Bold)
        };

        _detailItem = new ToolStripMenuItem("…")
        {
            Enabled = false
        };

        _switchNowItem = new ToolStripMenuItem("Switch to standing now", null, OnSwitchNowClick);

        _pauseItem = new ToolStripMenuItem("Pause until tomorrow", null, OnPauseClick);

        var settingsItem = new ToolStripMenuItem("Settings…", null, OnSettingsClick);
        var exitItem = new ToolStripMenuItem("Exit", null, OnExitClick);

        _menu = new ContextMenuStrip();
        _menu.Items.Add(_statusItem);
        _menu.Items.Add(_detailItem);
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(_switchNowItem);
        _menu.Items.Add(_pauseItem);
        _menu.Items.Add(settingsItem);
        _menu.Items.Add(new ToolStripSeparator());
        _menu.Items.Add(exitItem);

        _trayIcon = new NotifyIcon
        {
            Icon = LoadIcon(),
            Text = "Desk Reminder",
            ContextMenuStrip = _menu,
            Visible = true
        };
        _trayIcon.DoubleClick += OnSettingsClick;

        // Refresh status every time the menu opens so the detail line is always current
        _menu.Opening += (_, _) => RefreshStatus();

        // Update tooltip text in real time as the user hovers over the tray icon
        _trayIcon.MouseMove += (_, _) => RefreshStatus();

        RefreshStatus();
    }

    // ── Event handlers ────────────────────────────────────────────────────

    private void OnSwitchDue(object? sender, DeskState currentState)
    {
        NotificationService.ShowSwitchReminder(currentState);
        RefreshStatus();
    }

    private void OnSettingsClick(object? sender, EventArgs e)
    {
        using var form = new SettingsForm(_settings);
        if (form.ShowDialog() == DialogResult.OK)
        {
            // Reload saved settings and update dependent services
            _settings = AppSettings.Load();
            _deskService.UpdateSettings(_settings);
            RefreshStatus();
        }
    }

    private void OnPauseClick(object? sender, EventArgs e)
    {
        bool wasPaused = _settings.PausedUntilTomorrow
                         && _settings.PausedDate?.Date == DateTime.Today;

        if (wasPaused)
        {
            _settings.PausedUntilTomorrow = false;
            _settings.PausedDate = null;
            _pauseItem.Text = "Pause until tomorrow";
        }
        else
        {
            _settings.PausedUntilTomorrow = true;
            _settings.PausedDate = DateTime.Today;
            _pauseItem.Text = "Resume reminders";
        }

        _settings.Save();
        RefreshStatus();
    }

    private void OnSwitchNowClick(object? sender, EventArgs e)
    {
        // Manually switch to the next state
        _deskService.ConfirmSwitch();
        RefreshStatus();
    }

    private void OnExitClick(object? sender, EventArgs e)
    {
        _trayIcon.Visible = false;
        NotificationService.ClearToasts();
        _deskService.Dispose();
        Application.Exit();
    }

    // ── Helpers ───────────────────────────────────────────────────────────

    private void RefreshStatus()
    {
        bool paused = _settings.PausedUntilTomorrow
                      && _settings.PausedDate?.Date == DateTime.Today;
        bool active = _settings.IsActiveNow();

        string stateLabel = _deskService.CurrentState == DeskState.Sitting ? "Sitting" : "Standing";
        string nextLabel  = _deskService.CurrentState == DeskState.Sitting ? "Stand"   : "Sit down";

        string statusText;   // bold top line
        string detailText;   // subdued second line
        string tooltipText;  // tray tooltip (max 63 chars)

        if (paused)
        {
            statusText  = $"{stateLabel} – paused";
            detailText  = "Reminders paused until tomorrow";
            tooltipText = "Desk Reminder – paused";
        }
        else if (!active)
        {
            statusText  = $"{stateLabel} – outside active hours";
            detailText  = $"Active {_settings.ActiveStart:HH:mm} – {_settings.ActiveEnd:HH:mm}";
            tooltipText = "Desk Reminder – outside active hours";
        }
        else
        {
            string elapsed   = _deskService.ElapsedText();
            string remaining = _deskService.TimeRemainingText();
            string nextAt    = _deskService.NextSwitchAt.ToString("h:mm tt");

            statusText  = stateLabel;
            detailText  = $"{elapsed} elapsed  ·  {nextLabel} in {remaining} (at {nextAt})";
            tooltipText = $"Desk Reminder – {stateLabel.ToLower()} {elapsed}";
        }

        _statusItem.Text = statusText;
        _detailItem.Text = detailText;

        // Windows caps NotifyIcon.Text at 63 characters
        _trayIcon.Text = tooltipText.Length > 63 ? tooltipText[..63] : tooltipText;

        _pauseItem.Text = paused ? "Resume reminders" : "Pause until tomorrow";

        // Update the switch menu item text based on current state
        string switchToState = _deskService.CurrentState == DeskState.Sitting ? "standing" : "sitting";
        _switchNowItem.Text = $"Switch to {switchToState} now";
        _switchNowItem.Enabled = active && !paused;
    }

    private static Icon LoadIcon()
    {
        // Try to load the embedded desk.ico; fall back to a built-in system icon.
        try
        {
            var asm = System.Reflection.Assembly.GetExecutingAssembly();
            using var stream = asm.GetManifestResourceStream("DeskReminder.Resources.desk.ico");
            if (stream is not null)
                return new Icon(stream);
        }
        catch { /* fall through */ }

        return SystemIcons.Application;
    }
}
