using DeskReminder.Models;
using DeskReminder.Services;

namespace DeskReminder.Forms;

public class SettingsForm : Form
{
    private readonly AppSettings _settings;

    // Controls
    private readonly DateTimePicker _startPicker;
    private readonly DateTimePicker _endPicker;
    private readonly NumericUpDown _sittingNud;
    private readonly NumericUpDown _standingNud;
    private readonly CheckBox _startupCheck;
    private readonly Button _saveBtn;
    private readonly Button _cancelBtn;

    public SettingsForm(AppSettings settings)
    {
        _settings = settings;

        // ── Form chrome ──────────────────────────────────────────────────
        Text = "Desk Reminder – Settings";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(340, 280);
        Padding = new Padding(16);

        // ── Helper ───────────────────────────────────────────────────────
        Label Lbl(string text, int y) => new Label
        {
            Text = text,
            AutoSize = true,
            Location = new Point(16, y)
        };

        // ── Active hours ─────────────────────────────────────────────────
        int y = 16;
        Controls.Add(new Label
        {
            Text = "Active hours",
            Font = new Font(Font, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(16, y)
        });
        y += 24;

        Controls.Add(Lbl("Start:", y + 3));
        _startPicker = new DateTimePicker
        {
            Format = DateTimePickerFormat.Time,
            ShowUpDown = true,
            Location = new Point(80, y),
            Width = 100,
            Value = DateTime.Today.Add(_settings.ActiveStart.ToTimeSpan())
        };
        Controls.Add(_startPicker);

        Controls.Add(Lbl("End:", y + 3 + 32));
        _endPicker = new DateTimePicker
        {
            Format = DateTimePickerFormat.Time,
            ShowUpDown = true,
            Location = new Point(80, y + 32),
            Width = 100,
            Value = DateTime.Today.Add(_settings.ActiveEnd.ToTimeSpan())
        };
        Controls.Add(_endPicker);
        y += 80;

        // ── Intervals ────────────────────────────────────────────────────
        Controls.Add(new Label
        {
            Text = "Switch intervals (minutes)",
            Font = new Font(Font, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(16, y)
        });
        y += 24;

        Controls.Add(Lbl("Sitting:", y + 3));
        _sittingNud = new NumericUpDown
        {
            Minimum = 1, Maximum = 480,
            Value = _settings.SittingMinutes,
            Location = new Point(80, y),
            Width = 70
        };
        Controls.Add(_sittingNud);

        Controls.Add(Lbl("Standing:", y + 3 + 32));
        _standingNud = new NumericUpDown
        {
            Minimum = 1, Maximum = 480,
            Value = _settings.StandingMinutes,
            Location = new Point(80, y + 32),
            Width = 70
        };
        Controls.Add(_standingNud);
        y += 80;

        // ── Startup ──────────────────────────────────────────────────────
        _startupCheck = new CheckBox
        {
            Text = "Start automatically with Windows",
            Checked = _settings.StartWithWindows,
            AutoSize = true,
            Location = new Point(16, y)
        };
        Controls.Add(_startupCheck);
        y += 36;

        // ── Buttons ──────────────────────────────────────────────────────
        _saveBtn = new Button
        {
            Text = "Save",
            DialogResult = DialogResult.OK,
            Location = new Point(ClientSize.Width - 172, y),
            Width = 75
        };
        _cancelBtn = new Button
        {
            Text = "Cancel",
            DialogResult = DialogResult.Cancel,
            Location = new Point(ClientSize.Width - 91, y),
            Width = 75
        };

        Controls.Add(_saveBtn);
        Controls.Add(_cancelBtn);
        AcceptButton = _saveBtn;
        CancelButton = _cancelBtn;

        _saveBtn.Click += OnSave;
    }

    private void OnSave(object? sender, EventArgs e)
    {
        _settings.ActiveStart = TimeOnly.FromDateTime(_startPicker.Value);
        _settings.ActiveEnd = TimeOnly.FromDateTime(_endPicker.Value);
        _settings.SittingMinutes = (int)_sittingNud.Value;
        _settings.StandingMinutes = (int)_standingNud.Value;
        _settings.StartWithWindows = _startupCheck.Checked;

        _settings.Save();
        StartupService.Sync(_settings.StartWithWindows);
    }
}
