using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Sidg.Breeze.Wpf.Theming;

namespace Sidg.Breeze.Wpf.Controls;

/// <summary>
/// Kirigami-style modal OverlaySheet with dimmed scrim, scale+fade animation,
/// click-outside dismiss, and Esc support.
/// </summary>
public class OverlaySheet : ContentControl
{
    private Border? _scrim;
    private Border? _sheet;
    private ScaleTransform? _sheetScale;

    static OverlaySheet()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(OverlaySheet),
            new FrameworkPropertyMetadata(typeof(OverlaySheet)));
    }

    public static readonly DependencyProperty IsOpenProperty =
        DependencyProperty.Register(nameof(IsOpen), typeof(bool), typeof(OverlaySheet),
            new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnIsOpenChanged));

    public static readonly DependencyProperty HeaderProperty =
        DependencyProperty.Register(nameof(Header), typeof(string), typeof(OverlaySheet),
            new PropertyMetadata(string.Empty));

    public bool IsOpen
    {
        get => (bool)GetValue(IsOpenProperty);
        set => SetValue(IsOpenProperty, value);
    }

    public string Header
    {
        get => (string)GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _scrim = GetTemplateChild("PART_Scrim") as Border;
        _sheet = GetTemplateChild("PART_Sheet") as Border;
        _sheetScale = GetTemplateChild("PART_SheetScale") as ScaleTransform;

        if (_scrim is not null)
            _scrim.MouseLeftButtonDown += (_, _) => IsOpen = false;

        if (GetTemplateChild("PART_CloseButton") is Button closeBtn)
            closeBtn.Click += (_, _) => IsOpen = false;

        Visibility = IsOpen ? Visibility.Visible : Visibility.Collapsed;
    }

    private static void OnIsOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is OverlaySheet sheet)
            sheet.AnimateState((bool)e.NewValue);
    }

    private void AnimateState(bool open)
    {
        if (_scrim is null || _sheet is null || _sheetScale is null)
        {
            Visibility = open ? Visibility.Visible : Visibility.Collapsed;
            return;
        }

        if (!BreezeThemeManager.Current.AreAnimationsEnabled)
        {
            _scrim.Opacity = open ? 1 : 0;
            _sheet.Opacity = open ? 1 : 0;
            _sheetScale.ScaleX = 1;
            _sheetScale.ScaleY = 1;
            Visibility = open ? Visibility.Visible : Visibility.Collapsed;
            return;
        }

        var dur = BreezeThemeManager.Current.ScaleDuration(open ? 200 : 150);
        if (open)
        {
            Visibility = Visibility.Visible;
            var ease = new BackEase { Amplitude = 0.22, EasingMode = EasingMode.EaseOut };
            _scrim.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, dur));
            _sheet.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, dur));
            _sheetScale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.92, 1, dur) { EasingFunction = ease });
            _sheetScale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.92, 1, dur) { EasingFunction = ease });
        }
        else
        {
            var fade = new DoubleAnimation(1, 0, dur);
            fade.Completed += (_, _) =>
            {
                if (!IsOpen) Visibility = Visibility.Collapsed;
            };
            _scrim.BeginAnimation(OpacityProperty, fade);
            _sheet.BeginAnimation(OpacityProperty, new DoubleAnimation(1, 0, dur));
            _sheetScale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1, 0.94, dur));
            _sheetScale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1, 0.94, dur));
        }
    }
}
