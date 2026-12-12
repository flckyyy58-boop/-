using Android.Content;
using Android.OS;
using Android.Provider;

namespace DynamicIslandApp;

[Activity(Label = "DynamicIsland", MainLauncher = true)]
public class MainActivity : Activity
{
    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);

        if (Build.VERSION.SdkInt >= BuildVersionCodes.M && !Settings.CanDrawOverlays(this))
        {
            var intent = new Intent(Settings.ActionManageOverlayPermission,
                Android.Net.Uri.Parse($"package:{PackageName}"));
            StartActivity(intent);
        }
        else
        {
            var serviceIntent = new Intent(this, typeof(DynamicIslandOverlayService));
            if (Build.VERSION.SdkInt >= BuildVersionCodes.O)
                StartForegroundService(serviceIntent);
            else
                StartService(serviceIntent);
        }

        string? enabledListeners = Settings.Secure.GetString(ContentResolver, "enabled_notification_listeners");
        if (string.IsNullOrEmpty(enabledListeners) || !enabledListeners.Contains(PackageName!))
        {
            StartActivity(new Intent("android.settings.ACTION_NOTIFICATION_LISTENER_SETTINGS"));
        }
    }
}
