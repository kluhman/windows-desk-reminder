using Microsoft.Toolkit.Uwp.Notifications;

namespace DeskReminder;

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        // The Microsoft.Toolkit.Uwp.Notifications library needs this to handle
        // toast activation when the app is re-launched by the notification platform.
        if (ToastNotificationManagerCompat.WasCurrentProcessToastActivated())
        {
            // The library's OnActivated callback fires automatically; we can exit
            // this secondary launch once it has been processed.
            Application.Run();
            return;
        }

        // Normal startup ─ single instance guard
        using var mutex = new System.Threading.Mutex(true, "DeskReminder_SingleInstance", out bool createdNew);
        if (!createdNew)
        {
            MessageBox.Show(
                "Desk Reminder is already running. Look for it in the system tray.",
                "Desk Reminder",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new TrayApplicationContext());
    }
}
