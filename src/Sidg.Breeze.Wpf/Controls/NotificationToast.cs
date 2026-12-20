using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Sidg.Breeze.Wpf.Theming;

namespace Sidg.Breeze.Wpf.Controls;

/// <summary>
/// Reusable animated Breeze toast notification banner.
/// </summary>
public class NotificationToast : Control
{
    private readonly DispatcherTimer _timer;
    private Border? _root;
    private TranslateTransform? _translate;

    static NotificationToast()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(NotificationToast),
            new FrameworkPropertyMetadata(typeof(NotificationToast)));
    }

    public static readonly DependencyProperty MessageProperty =
        DependencyProperty.Register(nameof(Message), typeof(string), typeof(NotificationToast),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty MessageTypeProperty =
        DependencyProperty.Register(nameof(MessageType), typeof(BreezeMessageType), typeof(NotificationToast),
            new PropertyMetadata(BreezeMessageType.Info));

    public string Message
    {
        get => (string)GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
    }

    public BreezeMessageType MessageType
    {
        get => (BreezeMessageType)GetValue(MessageTypeProperty);
        set => SetValue(MessageTypeProperty, value);
    }

    public NotificationToast()
    {
        IsHitTestVisible = false;
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2.2) };
        _timer.Tick += (_, _) =>
        {
            _timer.Stop();
            Hide();
        };
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _root = GetTemplateChild("PART_Root") as Border;
        _translate = GetTemplateChild("PART_Translate") as TranslateTransform;
        if (_root is not null) _root.Opacity = 0;
    }

    public void Show(string message, BreezeMessageType type = BreezeMessageType.Info, int durationMs = 2200)
    {
        Message = message;
        MessageType = type;

        _timer.Stop();
        _timer.Interval = TimeSpan.FromMilliseconds(durationMs);
        _timer.Start();

        if (_root is null || _translate is null) return;

        if (!BreezeThemeManager.Current.AreAnimationsEnabled)
        {
            _root.Opacity = 1;
            _translate.Y = 0;
            return;
        }

        var dur = BreezeThemeManager.Current.ScaleDuration(200);
        _root.BeginAnimation(OpacityProperty, new DoubleAnimation(1, dur));
        _translate.BeginAnimation(TranslateTransform.YProperty,
            new DoubleAnimation(0, dur) { EasingFunction = new BackEase { Amplitude = 0.25, EasingMode = EasingMode.EaseOut } });
    }

    public void Hide()
    {
        if (_root is null || _translate is null) return;

        if (!BreezeThemeManager.Current.AreAnimationsEnabled)
        {
            _root.Opacity = 0;
            _translate.Y = 16;
            return;
        }

        var dur = BreezeThemeManager.Current.ScaleDuration(200);
        _root.BeginAnimation(OpacityProperty, new DoubleAnimation(0, dur));
        _translate.BeginAnimation(TranslateTransform.YProperty,
            new DoubleAnimation(16, dur) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn } });
    }
}
