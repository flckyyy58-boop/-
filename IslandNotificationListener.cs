using Android.App;
using Android.Content;
using Android.Graphics;
using Android.Media;
using Android.Media.Session;
using Android.OS;
using Android.Runtime;
using Android.Service.Notification;

namespace DynamicIslandApp;

[Service(
    Name = "com.companyname.dynamicislandapp.IslandNotificationListener",
    Permission = "android.permission.BIND_NOTIFICATION_LISTENER_SERVICE",
    Exported = true)]
[IntentFilter(new[] { "android.service.notification.NotificationListenerService" })]
public class IslandNotificationListener : NotificationListenerService
{
    private MediaSessionManager? _mediaSessionManager;
    private MediaController? _activeController;
    private MediaCallback? _mediaCallback;

    public override void OnListenerConnected()
    {
        base.OnListenerConnected();
        _mediaSessionManager = (MediaSessionManager?)GetSystemService(MediaSessionService);
        var componentName = new ComponentName(this, Java.Lang.Class.FromType(typeof(IslandNotificationListener)));

        _mediaSessionManager?.AddOnActiveSessionsChangedListener(new SessionListener(this), componentName);
        UpdateActiveMediaSessions(_mediaSessionManager?.GetActiveSessions(componentName));
    }

    public override void OnNotificationPosted(StatusBarNotification? sbn)
    {
        if (sbn?.Notification == null) return;

        var extras = sbn.Notification.Extras;
        string title = extras?.GetString(Notification.ExtraTitle) ?? "";
        string text = extras?.GetString(Notification.ExtraText) ?? "";
        string category = sbn.Notification.Category ?? "";

        if (category == Notification.CategoryCall)
        {
            IslandEventBus.Publish(new IslandActivityData
            {
                Type = IslandActivityType.Call,
                PackageName = sbn.PackageName ?? "",
                Title = title,
                Subtitle = string.IsNullOrEmpty(text) ? "Вызов..." : text
            });
            return;
        }

        bool isTimer = extras?.GetBoolean(Notification.ExtraChronometerCountDown) == true;
        if (isTimer || category == Notification.CategoryNavigation || category == Notification.CategoryAlarm)
        {
            IslandEventBus.Publish(new IslandActivityData
            {
                Type = IslandActivityType.Timer,
                PackageName = sbn.PackageName ?? "",
                Title = title,
                Subtitle = text,
                EndTimeMillis = sbn.Notification.When
            });
        }
    }

    public override void OnNotificationRemoved(StatusBarNotification? sbn)
    {
        if (_activeController == null)
        {
            IslandEventBus.Publish(new IslandActivityData { Type = IslandActivityType.Idle });
        }
    }

    internal void UpdateActiveMediaSessions(IList<MediaController>? controllers)
    {
        if (controllers == null || controllers.Count == 0)
        {
            _activeController = null;
            IslandEventBus.Publish(new IslandActivityData { Type = IslandActivityType.Idle });
            return;
        }

        var controller = controllers[0];
        if (_activeController != null && _mediaCallback != null)
        {
            _activeController.UnregisterCallback(_mediaCallback);
        }

        _activeController = controller;
        _mediaCallback = new MediaCallback(this, controller);
        controller.RegisterCallback(_mediaCallback);
        PublishMediaState(controller);
    }

    internal void PublishMediaState(MediaController controller)
    {
        var metadata = controller.Metadata;
        var state = controller.PlaybackState;

        string title = metadata?.GetString(MediaMetadata.MetadataKeyTitle) ?? "Музыка";
        string artist = metadata?.GetString(MediaMetadata.MetadataKeyArtist) ?? "";
        Bitmap? art = metadata?.GetBitmap(MediaMetadata.MetadataKeyAlbumArt)
                      ?? metadata?.GetBitmap(MediaMetadata.MetadataKeyArt);

        bool isPlaying = state?.State == PlaybackStateCode.Playing;

        IslandEventBus.Publish(new IslandActivityData
        {
            Type = IslandActivityType.Media,
            PackageName = controller.PackageName ?? "",
            Title = title,
            Subtitle = artist,
            Artwork = art,
            IsPlaying = isPlaying,
            MediaController = controller
        });
    }

    private class SessionListener(IslandNotificationListener parent)
        : Java.Lang.Object, MediaSessionManager.IOnActiveSessionsChangedListener
    {
        public void OnActiveSessionsChanged(IList<MediaController>? controllers)
            => parent.UpdateActiveMediaSessions(controllers);
    }

    private class MediaCallback(IslandNotificationListener parent, MediaController controller)
        : MediaController.Callback
    {
        public override void OnMetadataChanged(MediaMetadata? metadata)
            => parent.PublishMediaState(controller);

        public override void OnPlaybackStateChanged(PlaybackState? state)
            => parent.PublishMediaState(controller);
    }
}
