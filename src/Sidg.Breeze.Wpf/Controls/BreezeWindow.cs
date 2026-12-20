using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shell;
using Sidg.Breeze.Wpf.Interop;
using Sidg.Breeze.Wpf.Theming;

namespace Sidg.Breeze.Wpf.Controls;

/// <summary>
/// Frameless KDE Plasma 6 Breeze window with:
/// - Custom circular macOS-left or classic KDE-right caption buttons
/// - Inactive window dimming like KWin
/// - Win32 WM_GETMINMAXINFO maximize fix (titlebar never clips)
/// - Real KWin-style spring-physics Wobbly Windows effect
/// - Smooth custom animations for Minimize, Restore, and Maximize
/// </summary>
public class BreezeWindow : Window
{
    private readonly WobblyController _wobbly;
    private FrameworkElement? _animFrame;
    private ScaleTransform? _animScale;
    private TranslateTransform? _animTranslate;
    private WindowState _previousState = WindowState.Normal;
    private bool _isMinimizing;

    static BreezeWindow()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(BreezeWindow),
            new FrameworkPropertyMetadata(typeof(BreezeWindow)));
    }

    public static readonly DependencyProperty TitleBarButtonsSideProperty =
        DependencyProperty.Register(nameof(TitleBarButtonsSide), typeof(BreezeTitleBarButtonsSide), typeof(BreezeWindow),
            new PropertyMetadata(BreezeTitleBarButtonsSide.Left));

    public static readonly DependencyProperty TitleBarHeightProperty =
        DependencyProperty.Register(nameof(TitleBarHeight), typeof(double), typeof(BreezeWindow),
            new PropertyMetadata(40.0, OnChromePropertyChanged));

    public static readonly DependencyProperty HeaderContentProperty =
        DependencyProperty.Register(nameof(HeaderContent), typeof(object), typeof(BreezeWindow),
            new PropertyMetadata(null));

    public static readonly DependencyProperty FooterContentProperty =
        DependencyProperty.Register(nameof(FooterContent), typeof(object), typeof(BreezeWindow),
            new PropertyMetadata(null));

    public static readonly DependencyProperty SubtitleProperty =
        DependencyProperty.Register(nameof(Subtitle), typeof(string), typeof(BreezeWindow),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty UseRoundedCornersProperty =
        DependencyProperty.Register(nameof(UseRoundedCorners), typeof(bool), typeof(BreezeWindow),
            new PropertyMetadata(true, (_, _) => { }));

    public static readonly DependencyProperty IsWobblyEnabledProperty =
        DependencyProperty.Register(nameof(IsWobblyEnabled), typeof(bool), typeof(BreezeWindow),
            new PropertyMetadata(true, OnWobblyChanged));

    public static readonly DependencyProperty WobblyIntensityProperty =
        DependencyProperty.Register(nameof(WobblyIntensity), typeof(double), typeof(BreezeWindow),
            new PropertyMetadata(0.85, OnWobblyChanged));

    public static readonly DependencyProperty AreWindowAnimationsEnabledProperty =
        DependencyProperty.Register(nameof(AreWindowAnimationsEnabled), typeof(bool), typeof(BreezeWindow),
            new PropertyMetadata(true));

    public BreezeTitleBarButtonsSide TitleBarButtonsSide
    {
        get => (BreezeTitleBarButtonsSide)GetValue(TitleBarButtonsSideProperty);
        set => SetValue(TitleBarButtonsSideProperty, value);
    }

    public double TitleBarHeight
    {
        get => (double)GetValue(TitleBarHeightProperty);
        set => SetValue(TitleBarHeightProperty, value);
    }

    public object? HeaderContent
    {
        get => GetValue(HeaderContentProperty);
        set => SetValue(HeaderContentProperty, value);
    }

    public object? FooterContent
    {
        get => GetValue(FooterContentProperty);
        set => SetValue(FooterContentProperty, value);
    }

    public string Subtitle
    {
        get => (string)GetValue(SubtitleProperty);
        set => SetValue(SubtitleProperty, value);
    }

    public bool UseRoundedCorners
    {
        get => (bool)GetValue(UseRoundedCornersProperty);
        set => SetValue(UseRoundedCornersProperty, value);
    }

    public bool IsWobblyEnabled
    {
        get => (bool)GetValue(IsWobblyEnabledProperty);
        set => SetValue(IsWobblyEnabledProperty, value);
    }

    public double WobblyIntensity
    {
        get => (double)GetValue(WobblyIntensityProperty);
        set => SetValue(WobblyIntensityProperty, value);
    }

    public bool AreWindowAnimationsEnabled
    {
        get => (bool)GetValue(AreWindowAnimationsEnabledProperty);
        set => SetValue(AreWindowAnimationsEnabledProperty, value);
    }

    public BreezeWindow()
    {
        WindowStyle = WindowStyle.None;
        ResizeMode = ResizeMode.CanResize;
        UseLayoutRounding = true;
        SnapsToDevicePixels = true;

        _wobbly = new WobblyController(this)
        {
            IsEnabled = IsWobblyEnabled,
            Intensity = WobblyIntensity
        };

        ApplyWindowChrome();

        SourceInitialized += OnSourceInitialized;
        StateChanged += OnWindowStateChanged;
        Closed += (_, _) => BreezeThemeManager.Current.ThemeChanged -= OnThemeChanged;
        BreezeThemeManager.Current.ThemeChanged += OnThemeChanged;

        CommandBindings.Add(new CommandBinding(SystemCommands.CloseWindowCommand, (_, _) => Close()));
        CommandBindings.Add(new CommandBinding(SystemCommands.MinimizeWindowCommand, (_, _) => MinimizeAnimated()));
        CommandBindings.Add(new CommandBinding(SystemCommands.MaximizeWindowCommand, (_, _) => ToggleMaximizeAnimated()));
        CommandBindings.Add(new CommandBinding(SystemCommands.RestoreWindowCommand, (_, _) => ToggleMaximizeAnimated()));
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        NativeWindowHelper.AttachMaximizeFix(this);
        RefreshDwm();
        _wobbly.ResetPositionBaseline();
    }

    private void OnThemeChanged(object? sender, EventArgs e)
    {
        if (IsLoaded)
            RefreshDwm();
    }

    private static void OnChromePropertyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is BreezeWindow w)
            w.ApplyWindowChrome();
    }

    private static void OnWobblyChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is BreezeWindow w)
        {
            w._wobbly.IsEnabled = w.IsWobblyEnabled;
            w._wobbly.Intensity = w.WobblyIntensity;
            if (!w.IsWobblyEnabled)
                w._wobbly.Reset();
        }
    }

    private void ApplyWindowChrome()
    {
        var chrome = new WindowChrome
        {
            CaptionHeight = TitleBarHeight,
            ResizeBorderThickness = new Thickness(6),
            GlassFrameThickness = new Thickness(0),
            CornerRadius = new CornerRadius(0),
            UseAeroCaptionButtons = false
        };
        WindowChrome.SetWindowChrome(this, chrome);
    }

    public void RefreshDwm()
    {
        bool isDark = BreezeThemeManager.Current.Theme == BreezeTheme.Dark;
        bool rounded = UseRoundedCorners && WindowState != WindowState.Maximized;
        Color? border = WindowState == WindowState.Maximized
            ? null
            : (TryFindResource("Breeze.WindowBorderColorRef") as SolidColorBrush)?.Color;

        NativeWindowHelper.ApplyDwmAttributes(this, isDark, rounded, border);
    }

    /// <summary>
    /// Manually triggers a jelly wobble impulse (great for testing Wobbly Windows without dragging).
    /// </summary>
    public void TriggerWobbleTest()
    {
        if (WindowState == WindowState.Maximized)
            WindowState = WindowState.Normal;

        bool wasEnabled = _wobbly.IsEnabled;
        _wobbly.IsEnabled = true;
        _wobbly.ApplyImpulse(42, -18);
        _wobbly.IsEnabled = wasEnabled;
    }

    public void MinimizeAnimated()
    {
        if (_isMinimizing) return;
        _wobbly.Reset();

        if (!AreWindowAnimationsEnabled || !BreezeThemeManager.Current.AreAnimationsEnabled || _animFrame is null || _animScale is null || _animTranslate is null)
        {
            WindowState = WindowState.Minimized;
            return;
        }

        _isMinimizing = true;
        var dur = BreezeThemeManager.Current.ScaleDuration(165);
        var ease = new CubicEase { EasingMode = EasingMode.EaseIn };

        var fade = new DoubleAnimation(1.0, 0.0, dur) { EasingFunction = ease };
        fade.Completed += (_, _) =>
        {
            WindowState = WindowState.Minimized;
            ResetAnimFrame();
            _isMinimizing = false;
        };

        _animFrame.BeginAnimation(OpacityProperty, fade);
        _animScale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1.0, 0.86, dur) { EasingFunction = ease });
        _animScale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1.0, 0.86, dur) { EasingFunction = ease });
        _animTranslate.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, 44, dur) { EasingFunction = ease });
    }

    public void ToggleMaximizeAnimated()
    {
        _wobbly.Reset();
        WindowState = WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;
    }

    private void OnWindowStateChanged(object? sender, EventArgs e)
    {
        var current = WindowState;
        RefreshDwm();
        _wobbly.Reset();
        _wobbly.ResetPositionBaseline();

        if (AreWindowAnimationsEnabled && BreezeThemeManager.Current.AreAnimationsEnabled && _animFrame is not null && _animScale is not null && _animTranslate is not null)
        {
            if (_previousState == WindowState.Minimized && current != WindowState.Minimized)
            {
                // Smooth restore-from-minimize animation (scale up + slide up + fade in)
                PlayStateAnimation(fromScale: 0.88, fromY: 34, fromOpacity: 0.0, ms: 230, bounce: true);
            }
            else if (current == WindowState.Maximized && _previousState == WindowState.Normal)
            {
                // Smooth maximize zoom-in animation
                PlayStateAnimation(fromScale: 0.955, fromY: 8, fromOpacity: 0.78, ms: 210, bounce: false);
            }
            else if (current == WindowState.Normal && _previousState == WindowState.Maximized)
            {
                // Smooth restore zoom-down animation
                PlayStateAnimation(fromScale: 1.035, fromY: -6, fromOpacity: 0.82, ms: 200, bounce: false);
            }
        }

        _previousState = current;
    }

    private void PlayStateAnimation(double fromScale, double fromY, double fromOpacity, double ms, bool bounce)
    {
        if (_animFrame is null || _animScale is null || _animTranslate is null) return;

        var dur = BreezeThemeManager.Current.ScaleDuration(ms);
        IEasingFunction ease = bounce
            ? new BackEase { Amplitude = 0.18, EasingMode = EasingMode.EaseOut }
            : new CubicEase { EasingMode = EasingMode.EaseOut };

        _animFrame.BeginAnimation(OpacityProperty, new DoubleAnimation(fromOpacity, 1.0, dur) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
        _animScale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(fromScale, 1.0, dur) { EasingFunction = ease });
        _animScale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(fromScale, 1.0, dur) { EasingFunction = ease });
        _animTranslate.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(fromY, 0.0, dur) { EasingFunction = ease });
    }

    private void ResetAnimFrame()
    {
        if (_animFrame is not null)
        {
            _animFrame.BeginAnimation(OpacityProperty, null);
            _animFrame.Opacity = 1.0;
        }
        if (_animScale is not null)
        {
            _animScale.BeginAnimation(ScaleTransform.ScaleXProperty, null);
            _animScale.BeginAnimation(ScaleTransform.ScaleYProperty, null);
            _animScale.ScaleX = 1.0;
            _animScale.ScaleY = 1.0;
        }
        if (_animTranslate is not null)
        {
            _animTranslate.BeginAnimation(TranslateTransform.YProperty, null);
            _animTranslate.Y = 0.0;
        }
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();

        _animFrame = GetTemplateChild("PART_AnimFrame") as FrameworkElement;
        _animScale = GetTemplateChild("PART_AnimScale") as ScaleTransform;
        _animTranslate = GetTemplateChild("PART_AnimTranslate") as TranslateTransform;

        var wobblySkew = GetTemplateChild("PART_WobblySkew") as SkewTransform;
        var wobblyScale = GetTemplateChild("PART_WobblyScale") as ScaleTransform;
        var wobblyTranslate = GetTemplateChild("PART_WobblyTranslate") as TranslateTransform;
        var contentLag = GetTemplateChild("PART_ContentLag") as TranslateTransform;
        _wobbly.AttachTransforms(wobblySkew, wobblyScale, wobblyTranslate, contentLag);

        if (GetTemplateChild("PART_TitleBar") is UIElement titleBar)
        {
            titleBar.MouseLeftButtonDown += (_, e) =>
            {
                if (e.ClickCount == 2)
                {
                    ToggleMaximizeAnimated();
                    return;
                }
                if (e.ButtonState == MouseButtonState.Pressed)
                {
                    _wobbly.ResetPositionBaseline();
                    DragMove();
                }
            };
        }

        WireButton("PART_CloseButton", () => Close());
        WireButton("PART_MinimizeButton", MinimizeAnimated);
        WireButton("PART_MaximizeButton", ToggleMaximizeAnimated);
        WireButton("PART_CloseButtonRight", () => Close());
        WireButton("PART_MinimizeButtonRight", MinimizeAnimated);
        WireButton("PART_MaximizeButtonRight", ToggleMaximizeAnimated);
    }

    private void WireButton(string partName, Action action)
    {
        if (GetTemplateChild(partName) is Button btn)
            btn.Click += (_, _) => action();
    }
}
