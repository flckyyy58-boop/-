using Android.Graphics;
using Android.Media.Session;

namespace DynamicIslandApp;

public enum IslandActivityType
{
    Idle,
    Media,
    Call,
    Timer,
    System
}

public class IslandActivityData
{
    public IslandActivityType Type { get; set; } = IslandActivityType.Idle;
    public string PackageName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Subtitle { get; set; } = string.Empty;
    public Bitmap? Artwork { get; set; }
    public bool IsPlaying { get; set; }
    public long EndTimeMillis { get; set; }
    public MediaController? MediaController { get; set; }
}

public static class IslandEventBus
{
    public static event Action<IslandActivityData>? OnActivityUpdated;

    public static void Publish(IslandActivityData data)
    {
        OnActivityUpdated?.Invoke(data);
    }
}
