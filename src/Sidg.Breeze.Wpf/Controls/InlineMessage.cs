using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Sidg.Breeze.Wpf.Theming;

namespace Sidg.Breeze.Wpf.Controls;

/// <summary>
/// Kirigami-style InlineMessage (Info / Positive / Warning / Error) with optional close button
/// and smooth open/close animation.
/// </summary>
public class InlineMessage : Control
{
    private Border? _root;
    private TranslateTransform? _translate;

    static InlineMessage()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(InlineMessage),
            new FrameworkPropertyMetadata(typeof(InlineMessage)));
    }

    public static readonly DependencyProperty MessageTypeProperty =
        DependencyProperty.Register(nameof(MessageType), typeof(BreezeMessageType), typeof(InlineMessage),
            new PropertyMetadata(BreezeMessageType.Info));

    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(InlineMessage),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(nameof(Text), typeof(string), typeof(InlineMessage),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty IsClosableProperty =
        DependencyProperty.Register(nameof(IsClosable), typeof(bool), typeof(InlineMessage),
            new PropertyMetadata(false));

    public static readonly DependencyProperty IsOpenProperty =
        DependencyProperty.Register(nameof(IsOpen), typeof(bool), typeof(InlineMessage),
            new FrameworkPropertyMetadata(true, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsOpenChanged));

    public BreezeMessageType MessageType
    {
        get => (BreezeMessageType)GetValue(MessageTypeProperty);
        set => SetValue(MessageTypeProperty, value);
    }

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public bool IsClosable
    {
        get => (bool)GetValue(IsClosableProperty);
        set => SetValue(IsClosableProperty, value);
    }

    public bool IsOpen
    {
        get => (bool)GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _root = GetTemplateChild("PART_Root") as Border;
        _translate = GetTemplateChild("PART_Translate") as TranslateTransform;

        if (GetTemplateChild("PART_CloseButton") is Button closeBtn)
            closeBtn.Click += (_, _) => IsOpen = false;

        Visibility = IsOpen ? Visibility.Visible : Visibility.Collapsed;
        if (_root is not null) _root.Opacity = IsOpen ? 1.0 : 0.0;
    }

    private static void OnIsOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is InlineMessage msg)
            msg.UpdateOpenState((bool)e.NewValue);
    }

    private void UpdateOpenState(bool open)
    {
        if (_root is null)
        {
            Visibility = open ? Visibility.Visible : Visibility.Collapsed;
            return;
        }

        if (!BreezeThemeManager.Current.AreAnimationsEnabled)
        {
            _root.Opacity = open ? 1.0 : 0.0;
            if (_translate is not null) _translate.Y = 0;
            Visibility = open ? Visibility.Visible : Visibility.Collapsed;
            return;
        }

        if (open)
        {
            Visibility = Visibility.Visible;
            var dur = BreezeThemeManager.Current.ScaleDuration(180);
            _root.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, dur));
            _translate?.BeginAnimation(TranslateTransform.YProperty,
                new DoubleAnimation(-8, 0, dur) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut } });
        }
        else
        {
            var dur = BreezeThemeManager.Current.ScaleDuration(140);
            var fade = new DoubleAnimation(1, 0, dur);
            fade.Completed += (_, _) =>
            {
                if (!IsOpen) Visibility = Visibility.Collapsed;
            };
            _root.BeginAnimation(OpacityProperty, fade);
            _translate?.BeginAnimation(TranslateTransform.YProperty,
                new DoubleAnimation(0, -6, dur) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn } });
        }
    }
}
