using DeskReminder.Models;

namespace DeskReminder.Services;

/// <summary>
/// Tracks what state the desk is currently in (sitting/standing) and fires
/// an event when it is time to switch.
/// </summary>
public class DeskStateService : IDisposable
{
    public DeskState CurrentState { get; private set; } = DeskState.Sitting;
    public DateTime NextSwitchAt { get; private set; }

    /// <summary>When the current state began (reset each time the state changes).</summary>
    public DateTime CurrentStateStartedAt { get; private set; } = DateTime.Now;

    /// <summary>Tracks whether we were inside active hours on the last tick.</summary>
    private bool _wasActiveLastTick = false;

    /// <summary>Fired on the UI thread when it is time to switch.</summary>
    public event EventHandler<DeskState>? SwitchDue;

    private readonly System.Windows.Forms.Timer _timer;
    private AppSettings _settings;

    public DeskStateService(AppSettings settings)
    {
        _settings = settings;
        NextSwitchAt = DateTime.Now.AddMinutes(_settings.SittingMinutes);

        _timer = new System.Windows.Forms.Timer { Interval = 15_000 }; // check every 15 s
        _timer.Tick += OnTick;
        _timer.Start();
    }

    public void UpdateSettings(AppSettings settings)
    {
        _settings = settings;
    }

    /// <summary>
    /// Called by the notification handler when the user acknowledges the switch.
    /// Advances to the next state and resets the countdown.
    /// </summary>
    public void ConfirmSwitch()
    {
        CurrentState = CurrentState == DeskState.Sitting ? DeskState.Standing : DeskState.Sitting;
        CurrentStateStartedAt = DateTime.Now;
        ResetCountdown();
    }

    /// <summary>Snooze: delay the next reminder by 5 minutes without changing state.</summary>
    public void Snooze(int minutes = 5)
    {
        NextSwitchAt = DateTime.Now.AddMinutes(minutes);
    }

    /// <summary>Resets the countdown using the duration appropriate for the CURRENT state.</summary>
    public void ResetCountdown()
    {
        int minutes = CurrentState == DeskState.Sitting
            ? _settings.SittingMinutes
            : _settings.StandingMinutes;

        NextSwitchAt = DateTime.Now.AddMinutes(minutes);
    }

    /// <summary>How long the user has been in the current state.</summary>
    public TimeSpan Elapsed => DateTime.Now - CurrentStateStartedAt;

    /// <summary>Returns a human-readable string showing elapsed time in the current state.</summary>
    public string ElapsedText()
    {
        var e = Elapsed;
        if (e.TotalHours >= 1)
            return $"{(int)e.TotalHours}h {e.Minutes:D2}m";
        if (e.TotalMinutes >= 1)
            return $"{(int)e.TotalMinutes}m";
        return $"{(int)e.TotalSeconds}s";
    }

    /// <summary>Returns a human-readable string showing time remaining until next switch.</summary>
    public string TimeRemainingText()
    {
        var remaining = NextSwitchAt - DateTime.Now;
        if (remaining <= TimeSpan.Zero) return "now";
        if (remaining.TotalHours >= 1)
            return $"{(int)remaining.TotalHours}h {remaining.Minutes:D2}m";
        if (remaining.TotalMinutes < 1)
            return $"{(int)remaining.TotalSeconds}s";
        return $"{(int)remaining.TotalMinutes}m";
    }

    private void OnTick(object? sender, EventArgs e)
    {
        bool isActiveNow = _settings.IsActiveNow();

        // Check if we're transitioning FROM outside active hours TO inside active hours
        if (isActiveNow && !_wasActiveLastTick)
        {
            // Entering active hours - reset to starting position
            CurrentState = _settings.StartingPosition;
            CurrentStateStartedAt = DateTime.Now;
            ResetCountdown();
        }

        _wasActiveLastTick = isActiveNow;

        if (!isActiveNow) return;
        if (DateTime.Now < NextSwitchAt) return;

        // Fire the event; the UI layer will show the toast.
        // We do NOT advance state here – we wait for confirmation from the user.
        SwitchDue?.Invoke(this, CurrentState);

        // Push next check out by 2 minutes so we don't spam while waiting for ack.
        NextSwitchAt = DateTime.Now.AddMinutes(2);
    }

    public void Dispose()
    {
        _timer.Stop();
        _timer.Dispose();
    }
}
