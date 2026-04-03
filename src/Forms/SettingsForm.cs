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
    private readonly ComboBox _startingPositionCombo;
    private readonly Dictionary<DayOfWeek, CheckBox> _dayCheckboxes = new();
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
        ClientSize = new Size(340, 420);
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

        // ── Starting Position ────────────────────────────────────────────
        Controls.Add(Lbl("Start day in:", y + 3));
        _startingPositionCombo = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Location = new Point(95, y),
            Width = 100
        };
        _startingPositionCombo.Items.Add("Sitting");
        _startingPositionCombo.Items.Add("Standing");
        _startingPositionCombo.SelectedIndex = _settings.StartingPosition == DeskState.Sitting ? 0 : 1;
        Controls.Add(_startingPositionCombo);
        y += 36;

        // ── Active Days ──────────────────────────────────────────────────
        Controls.Add(new Label
        {
            Text = "Active days",
            Font = new Font(Font, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(16, y)
        });
        y += 24;

        // Create checkboxes for each day of the week
        var days = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, 
                          DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday };
        int xOffset = 16;
        foreach (var day in days)
        {
            var checkbox = new CheckBox
            {
                Text = day.ToString().Substring(0, 3), // Mon, Tue, etc.
                Checked = _settings.ActiveDays.Contains(day),
                AutoSize = true,
                Location = new Point(xOffset, y)
            };
            _dayCheckboxes[day] = checkbox;
            Controls.Add(checkbox);
            xOffset += 46;
        }
        y += 36;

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
        _settings.StartingPosition = _startingPositionCombo.SelectedIndex == 0 ? DeskState.Sitting : DeskState.Standing;
        
        // Save selected active days
        _settings.ActiveDays.Clear();
        foreach (var kvp in _dayCheckboxes)
        {
            if (kvp.Value.Checked)
                _settings.ActiveDays.Add(kvp.Key);
        }
        
        _settings.StartWithWindows = _startupCheck.Checked;

        _settings.Save();
        StartupService.Sync(_settings.StartWithWindows);
    }
}
