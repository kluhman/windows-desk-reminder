using DeskReminder.Models;
using Microsoft.Toolkit.Uwp.Notifications;

namespace DeskReminder.Services;

/// <summary>
/// Displays Windows toast notifications and routes action button callbacks
/// back to the <see cref="DeskStateService"/>.
/// </summary>
public static class NotificationService
{
    private const string AppId = "DeskReminder";

    // Action argument constants – matched in OnActivated
    private const string ArgDone = "done";
    private const string ArgSnooze = "snooze";

    private static DeskStateService? _stateService;
    private static bool _subscribed;

    public static void Initialize(DeskStateService stateService)
    {
        _stateService = stateService;

        if (!_subscribed)
        {
            ToastNotificationManagerCompat.OnActivated += OnActivated;
            _subscribed = true;
        }
    }

    /// <summary>Shows a toast prompting the user to switch to <paramref name="nextState"/>.</summary>
    public static void ShowSwitchReminder(DeskState currentState)
    {
        var nextState = currentState == DeskState.Sitting ? DeskState.Standing : DeskState.Sitting;
        var nextStateLabel = nextState == DeskState.Standing ? "stand up" : "sit down";
        var emoji = nextState == DeskState.Standing ? "🧍" : "🪑";
        var title = nextState == DeskState.Standing
            ? "Time to stand!"
            : "Time to sit down!";
        var body = nextState == DeskState.Standing
            ? "You've been sitting for a while. Stand up and stretch!"
            : "Good standing session! Take a seat and rest.";

        new ToastContentBuilder()
            .AddText(title)
            .AddText(body)
            .AddButton(new ToastButton()
                .SetContent($"{emoji} {char.ToUpper(nextStateLabel[0]) + nextStateLabel[1..]} – done!")
                .AddArgument("action", ArgDone))
            .AddButton(new ToastButton()
                .SetContent("Snooze 5 min")
                .AddArgument("action", ArgSnooze))
            .SetToastDuration(ToastDuration.Long)
            .Show(toast =>
            {
                toast.Tag = "desk-reminder";
                toast.Group = "desk";
            });
    }

    /// <summary>Clears any lingering desk-reminder toast from the Action Center.</summary>
    public static void ClearToasts()
    {
        try
        {
            ToastNotificationManagerCompat.History.RemoveGroup("desk");
        }
        catch { /* swallow – not critical */ }
    }

    private static void OnActivated(ToastNotificationActivatedEventArgsCompat e)
    {
        if (_stateService is null) return;

        var args = ToastArguments.Parse(e.Argument);
        if (!args.TryGetValue("action", out string? action)) return;

        // Marshal back to UI thread (WinForms timer is already UI thread, but
        // toast callbacks arrive on a background thread).
        if (action == ArgDone)
        {
            SynchronizationContext.Current?.Post(_ => _stateService.ConfirmSwitch(), null);
            // If no sync context (app may be loading), just call directly
            if (SynchronizationContext.Current is null)
                _stateService.ConfirmSwitch();

            ClearToasts();
        }
        else if (action == ArgSnooze)
        {
            SynchronizationContext.Current?.Post(_ => _stateService.Snooze(), null);
            if (SynchronizationContext.Current is null)
                _stateService.Snooze();
        }
    }

    public static void Cleanup()
    {
        ToastNotificationManagerCompat.Uninstall();
    }
}
