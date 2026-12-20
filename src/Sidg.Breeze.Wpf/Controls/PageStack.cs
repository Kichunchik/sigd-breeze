using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Sidg.Breeze.Wpf.Theming;

namespace Sidg.Breeze.Wpf.Controls;

/// <summary>
/// Kirigami-style navigation stack with Back history and directional slide+fade transitions.
/// </summary>
public class PageStack : ContentControl
{
    private readonly Stack<object> _history = new();
    private ContentPresenter? _presenter;
    private TranslateTransform? _translate;

    static PageStack()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(PageStack),
            new FrameworkPropertyMetadata(typeof(PageStack)));
    }

    public int Depth => _history.Count + (Content is null ? 0 : 1);
    public bool CanGoBack => _history.Count > 0;

    public event EventHandler? NavigationChanged;

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _presenter = GetTemplateChild("PART_Presenter") as ContentPresenter;
        _translate = GetTemplateChild("PART_Translate") as TranslateTransform;
    }

    public void Push(object page, bool animate = true)
    {
        if (Content is not null)
            _history.Push(Content);

        Content = page;
        AnimateTransition(fromX: 28, animate);
        NavigationChanged?.Invoke(this, EventArgs.Empty);
    }

    public void ReplaceRoot(object page, bool animate = true)
    {
        _history.Clear();
        Content = page;
        AnimateTransition(fromX: 0, fromY: 12, animate);
        NavigationChanged?.Invoke(this, EventArgs.Empty);
    }

    public bool GoBack(bool animate = true)
    {
        if (_history.Count == 0) return false;
        Content = _history.Pop();
        AnimateTransition(fromX: -28, animate);
        NavigationChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    private void AnimateTransition(double fromX, bool animate) =>
        AnimateTransition(fromX, 0, animate);

    private void AnimateTransition(double fromX, double fromY, bool animate)
    {
        if (!animate || _presenter is null || _translate is null || !BreezeThemeManager.Current.AreAnimationsEnabled)
        {
            if (_presenter is not null) _presenter.Opacity = 1;
            if (_translate is not null) { _translate.X = 0; _translate.Y = 0; }
            return;
        }

        var dur = BreezeThemeManager.Current.ScaleDuration(220);
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };

        _presenter.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, dur) { EasingFunction = ease });
        _translate.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(fromX, 0, dur) { EasingFunction = ease });
        _translate.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(fromY, 0, dur) { EasingFunction = ease });
    }
}
