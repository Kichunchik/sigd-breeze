using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Sidg.Breeze.Wpf.Theming;

namespace Sidg.Breeze.Wpf.Controls;

/// <summary>
/// KDE Plasma 6 / Kirigami toggle switch that guarantees exact initial knob/track state
/// when IsChecked="True" at startup (no delayed jump or stuck animation),
/// and respects BreezeThemeManager.AnimationSpeed.
/// </summary>
public class BreezeSwitch : CheckBox
{
    private Border? _accentTrack;
    private TranslateTransform? _knobTransform;
    private TranslateTransform? _haloTransform;

    static BreezeSwitch()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(BreezeSwitch),
            new FrameworkPropertyMetadata(typeof(BreezeSwitch)));
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _accentTrack = GetTemplateChild("PART_AccentTrack") as Border;
        _knobTransform = GetTemplateChild("PART_KnobTransform") as TranslateTransform;
        _haloTransform = GetTemplateChild("PART_HaloTransform") as TranslateTransform;

        // Immediately sync visual state with zero startup flash
        SyncVisualState(animate: false);
    }

    protected override void OnChecked(RoutedEventArgs e)
    {
        base.OnChecked(e);
        SyncVisualState(animate: IsLoaded);
    }

    protected override void OnUnchecked(RoutedEventArgs e)
    {
        base.OnUnchecked(e);
        SyncVisualState(animate: IsLoaded);
    }

    private void SyncVisualState(bool animate)
    {
        bool on = IsChecked == true;
        double targetX = on ? 20.0 : 0.0;
        double targetOpacity = on ? 1.0 : 0.0;

        if (!animate || !BreezeThemeManager.Current.AreAnimationsEnabled)
        {
            _knobTransform?.BeginAnimation(TranslateTransform.XProperty, null);
            _haloTransform?.BeginAnimation(TranslateTransform.XProperty, null);
            _accentTrack?.BeginAnimation(OpacityProperty, null);

            if (_knobTransform is not null) _knobTransform.X = targetX;
            if (_haloTransform is not null) _haloTransform.X = targetX;
            if (_accentTrack is not null) _accentTrack.Opacity = targetOpacity;
            return;
        }

        var slideDuration = BreezeThemeManager.Current.ScaleDuration(on ? 210 : 180);
        var fadeDuration = BreezeThemeManager.Current.ScaleDuration(160);

        IEasingFunction easing = on
            ? new BackEase { Amplitude = 0.28, EasingMode = EasingMode.EaseOut }
            : new CubicEase { EasingMode = EasingMode.EaseOut };

        _knobTransform?.BeginAnimation(TranslateTransform.XProperty,
            new DoubleAnimation(targetX, slideDuration) { EasingFunction = easing });
        _haloTransform?.BeginAnimation(TranslateTransform.XProperty,
            new DoubleAnimation(targetX, slideDuration) { EasingFunction = easing });
        _accentTrack?.BeginAnimation(OpacityProperty,
            new DoubleAnimation(targetOpacity, fadeDuration));
    }
}
