using Android.Animation;
using Android.App;
using Android.Content;
using Android.Graphics;
using Android.Graphics.Drawables;
using Android.OS;
using Android.Runtime;
using Android.Views;
using Android.Views.Animations;
using Android.Widget;

namespace DynamicIslandApp;

[Service(Name = "com.companyname.dynamicislandapp.DynamicIslandOverlayService", Exported = false)]
public class DynamicIslandOverlayService : Service
{
    private IWindowManager? _windowManager;
    private FrameLayout? _rootContainer;
    private LinearLayout? _islandPill;
    private WindowManagerLayoutParams? _layoutParams;

    private ImageView? _artworkView;
    private TextView? _titleText;
    private TextView? _subtitleText;
    private LinearLayout? _controlsContainer;
    private ImageButton? _btnPrev, _btnPlayPause, _btnNext;

    private bool _isExpanded = false;
    private IslandActivityData _currentData = new();

    private int _compactWidthDp = 135;
    private int _compactHeightDp = 36;
    private int _expandedWidthDp = 350;
    private int _expandedHeightDp = 135;

    public override IBinder? OnBind(Intent? intent) => null;

    public override void OnCreate()
    {
        base.OnCreate();
        StartForegroundNotification();
        SetupOverlayWindow();
        IslandEventBus.OnActivityUpdated += HandleActivityUpdate;
    }

    private void StartForegroundNotification()
    {
        const string channelId = "dynamic_island_channel";
        if (Build.VERSION.SdkInt >= BuildVersionCodes.O)
        {
            var channel = new NotificationChannel(channelId, "Dynamic Island Service", NotificationImportance.Min);
            var manager = (NotificationManager?)GetSystemService(NotificationService);
            manager?.CreateNotificationChannel(channel);
        }

        var notification = new Notification.Builder(this, channelId)
            .SetContentTitle("Dynamic Island активен")
            .SetSmallIcon(Android.Resource.Drawable.IcDialogInfo)
            .Build();

        StartForeground(1001, notification);
    }

    private void SetupOverlayWindow()
    {
        _windowManager = GetSystemService(WindowService).JavaCast<IWindowManager>();
        _rootContainer = new FrameLayout(this);

        _islandPill = new LinearLayout(this) { Orientation = Orientation.Vertical };
        _islandPill.SetGravity(GravityFlags.CenterVertical);
        _islandPill.SetPadding(Dp(12), Dp(6), Dp(12), Dp(6));

        var bg = new GradientDrawable();
        bg.SetColor(Color.Black);
        bg.SetCornerRadius(Dp(28));
        _islandPill.Background = bg;

        var topRow = new LinearLayout(this) { Orientation = Orientation.Horizontal };
        topRow.SetGravity(GravityFlags.CenterVertical);

        _artworkView = new ImageView(this);
        var artParams = new LinearLayout.LayoutParams(Dp(24), Dp(24)) { RightMargin = Dp(8) };
        _artworkView.SetScaleType(ImageView.ScaleType.CenterCrop);
        _artworkView.Visibility = ViewStates.Gone;
        topRow.AddView(_artworkView, artParams);

        var textCol = new LinearLayout(this) { Orientation = Orientation.Vertical };
        _titleText = new TextView(this)
        {
            Text = "Dynamic Island",
            TextSize = 12f,
            Ellipsize = Android.Text.TextUtils.TruncateAt.End
        };
        _titleText.SetSingleLine(true);
        _titleText.SetTextColor(Color.White);
        _titleText.SetTypeface(null, TypefaceStyle.Bold);

        _subtitleText = new TextView(this)
        {
            Text = "",
            TextSize = 11f,
            Visibility = ViewStates.Gone,
            Ellipsize = Android.Text.TextUtils.TruncateAt.End
        };
        _subtitleText.SetSingleLine(true);
        _subtitleText.SetTextColor(Color.LightGray);

        textCol.AddView(_titleText);
        textCol.AddView(_subtitleText);
        topRow.AddView(textCol, new LinearLayout.LayoutParams(0, ViewGroup.LayoutParams.WrapContent, 1f));

        _islandPill.AddView(topRow);

        _controlsContainer = new LinearLayout(this)
        {
            Orientation = Orientation.Horizontal,
            Visibility = ViewStates.Gone
        };
        _controlsContainer.SetGravity(GravityFlags.Center);
        _controlsContainer.SetPadding(0, Dp(10), 0, 0);

        _btnPrev = CreateControlButton(Android.Resource.Drawable.IcMediaPrevious, () => _currentData.MediaController?.GetTransportControls().SkipToPrevious());
        _btnPlayPause = CreateControlButton(Android.Resource.Drawable.IcMediaPause, TogglePlayPause);
        _btnNext = CreateControlButton(Android.Resource.Drawable.IcMediaNext, () => _currentData.MediaController?.GetTransportControls().SkipToNext());

        _controlsContainer.AddView(_btnPrev);
        _controlsContainer.AddView(_btnPlayPause);
        _controlsContainer.AddView(_btnNext);
        _islandPill.AddView(_controlsContainer);

        _islandPill.Click += (s, e) => ToggleExpand();
        _islandPill.LongClick += (s, e) => OpenSourceApp();

        var pillParams = new FrameLayout.LayoutParams(Dp(_compactWidthDp), Dp(_compactHeightDp))
        {
            Gravity = GravityFlags.Top | GravityFlags.CenterHorizontal,
            TopMargin = Dp(8)
        };
        _rootContainer.AddView(_islandPill, pillParams);

        var windowType = Build.VERSION.SdkInt >= BuildVersionCodes.O
            ? WindowManagerTypes.ApplicationOverlay
            : WindowManagerTypes.Phone;

        _layoutParams = new WindowManagerLayoutParams(
            ViewGroup.LayoutParams.WrapContent,
            ViewGroup.LayoutParams.WrapContent,
            windowType,
            WindowManagerFlags.NotFocusable | WindowManagerFlags.LayoutInScreen | WindowManagerFlags.LayoutNoLimits,
            Format.Translucent)
        {
            Gravity = GravityFlags.Top | GravityFlags.CenterHorizontal
        };

        if (Build.VERSION.SdkInt >= BuildVersionCodes.P)
        {
            _layoutParams.LayoutInDisplayCutoutMode = LayoutInDisplayCutoutMode.ShortEdges;
        }

        _windowManager?.AddView(_rootContainer, _layoutParams);
    }

    private ImageButton CreateControlButton(int iconRes, Action onClick)
    {
        var btn = new ImageButton(this);
        btn.SetImageResource(iconRes);
        btn.SetColorFilter(Color.White);
        btn.SetBackgroundColor(Color.Transparent);
        btn.SetPadding(Dp(18), Dp(6), Dp(18), Dp(6));
        btn.Click += (s, e) => onClick();
        return btn;
    }

    private void TogglePlayPause()
    {
        var controls = _currentData.MediaController?.GetTransportControls();
        if (controls == null) return;

        if (_currentData.IsPlaying)
            controls.Pause();
        else
            controls.Play();
    }

    private void OpenSourceApp()
    {
        if (string.IsNullOrEmpty(_currentData.PackageName)) return;
        var launchIntent = PackageManager?.GetLaunchIntentForPackage(_currentData.PackageName);
        if (launchIntent != null)
        {
            launchIntent.AddFlags(ActivityFlags.NewTask);
            StartActivity(launchIntent);
            if (_isExpanded) ToggleExpand();
        }
    }

    private void ToggleExpand()
    {
        if (_islandPill == null) return;
        _isExpanded = !_isExpanded;

        int startW = _islandPill.Width;
        int endW = Dp(_isExpanded ? _expandedWidthDp : _compactWidthDp);
        int startH = _islandPill.Height;
        int endH = Dp(_isExpanded ? _expandedHeightDp : _compactHeightDp);

        var animator = ValueAnimator.OfFloat(0f, 1f);
        animator.SetDuration(320);
        animator.SetInterpolator(new OvershootInterpolator(0.85f));
        animator.Update += (s, e) =>
        {
            float f = (float)e.Animation!.AnimatedValue!;
            var lp = (FrameLayout.LayoutParams)_islandPill.LayoutParameters!;
            lp.Width = (int)(startW + (endW - startW) * f);
            lp.Height = (int)(startH + (endH - startH) * f);
            _islandPill.LayoutParameters = lp;
        };
        animator.Start();

        if (_artworkView != null && _currentData.Artwork != null)
        {
            var artLp = (LinearLayout.LayoutParams)_artworkView.LayoutParameters!;
            artLp.Width = Dp(_isExpanded ? 54 : 24);
            artLp.Height = Dp(_isExpanded ? 54 : 24);
            _artworkView.LayoutParameters = artLp;
        }

        if (_subtitleText != null)
            _subtitleText.Visibility = _isExpanded && !string.IsNullOrEmpty(_currentData.Subtitle)
                ? ViewStates.Visible : ViewStates.Gone;

        if (_controlsContainer != null)
            _controlsContainer.Visibility = _isExpanded && _currentData.Type == IslandActivityType.Media
                ? ViewStates.Visible : ViewStates.Gone;
    }

    private void HandleActivityUpdate(IslandActivityData data)
    {
        MainThreadHandler.Post(() =>
        {
            _currentData = data;
            if (_titleText != null)
                _titleText.Text = string.IsNullOrEmpty(data.Title) ? "Dynamic Island" : data.Title;

            if (_subtitleText != null)
                _subtitleText.Text = data.Subtitle;

            if (_artworkView != null)
            {
                if (data.Artwork != null)
                {
                    _artworkView.SetImageBitmap(data.Artwork);
                    _artworkView.Visibility = ViewStates.Visible;
                }
                else
                {
                    _artworkView.Visibility = ViewStates.Gone;
                }
            }

            if (_btnPlayPause != null)
            {
                _btnPlayPause.SetImageResource(data.IsPlaying
                    ? Android.Resource.Drawable.IcMediaPause
                    : Android.Resource.Drawable.IcMediaPlay);
            }

            if (!_isExpanded && _islandPill != null)
            {
                int targetW = data.Type == IslandActivityType.Idle ? Dp(_compactWidthDp) : Dp(210);
                var lp = (FrameLayout.LayoutParams)_islandPill.LayoutParameters!;
                lp.Width = targetW;
                _islandPill.LayoutParameters = lp;
            }
        });
    }

    private static readonly Handler MainThreadHandler = new(Looper.MainLooper!);
    private int Dp(int value) => (int)(value * Resources!.DisplayMetrics!.Density);

    public override void OnDestroy()
    {
        IslandEventBus.OnActivityUpdated -= HandleActivityUpdate;
        if (_rootContainer != null) _windowManager?.RemoveView(_rootContainer);
        base.OnDestroy();
    }
}
