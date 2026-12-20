using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;

namespace Sidg.Breeze.Wpf.Controls;

/// <summary>
/// KDE Breeze SpinBox with RepeatButtons (-/+), mouse wheel, keyboard Up/Down,
/// suffix formatting, and safe numeric parsing.
/// </summary>
public class SpinBox : Control
{
    private TextBox? _textBox;

    static SpinBox()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(SpinBox),
            new FrameworkPropertyMetadata(typeof(SpinBox)));
    }

    public static readonly DependencyProperty ValueProperty =
        DependencyProperty.Register(nameof(Value), typeof(double), typeof(SpinBox),
            new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnValueChanged, CoerceValue));

    public static readonly DependencyProperty MinimumProperty =
        DependencyProperty.Register(nameof(Minimum), typeof(double), typeof(SpinBox),
            new PropertyMetadata(0.0));

    public static readonly DependencyProperty MaximumProperty =
        DependencyProperty.Register(nameof(Maximum), typeof(double), typeof(SpinBox),
            new PropertyMetadata(100.0));

    public static readonly DependencyProperty StepProperty =
        DependencyProperty.Register(nameof(Step), typeof(double), typeof(SpinBox),
            new PropertyMetadata(1.0));

    public static readonly DependencyProperty SuffixProperty =
        DependencyProperty.Register(nameof(Suffix), typeof(string), typeof(SpinBox),
            new PropertyMetadata(string.Empty, OnFormatChanged));

    public static readonly DependencyProperty StringFormatProperty =
        DependencyProperty.Register(nameof(StringFormat), typeof(string), typeof(SpinBox),
            new PropertyMetadata("0", OnFormatChanged));

    public double Value
    {
        get => (double)GetValue(ValueProperty);
        set => SetValue(ValueProperty, value);
    }

    public double Minimum
    {
        get => (double)GetValue(MinimumProperty);
        set => SetValue(MinimumProperty, value);
    }

    public double Maximum
    {
        get => (double)GetValue(MaximumProperty);
        set => SetValue(MaximumProperty, value);
    }

    public double Step
    {
        get => (double)GetValue(StepProperty);
        set => SetValue(StepProperty, value);
    }

    public string Suffix
    {
        get => (string)GetValue(SuffixProperty);
        set => SetValue(SuffixProperty, value);
    }

    public string StringFormat
    {
        get => (string)GetValue(StringFormatProperty);
        set => SetValue(StringFormatProperty, value);
    }

    public event EventHandler<double>? ValueChanged;

    private static object CoerceValue(DependencyObject d, object baseValue)
    {
        var sb = (SpinBox)d;
        double v = (double)baseValue;
        return Math.Clamp(v, sb.Minimum, sb.Maximum);
    }

    private static void OnValueChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var sb = (SpinBox)d;
        sb.RefreshText();
        sb.ValueChanged?.Invoke(sb, (double)e.NewValue);
    }

    private static void OnFormatChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        ((SpinBox)d).RefreshText();
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _textBox = GetTemplateChild("PART_TextBox") as TextBox;

        if (GetTemplateChild("PART_Decrease") is RepeatButton dec)
            dec.Click += (_, _) => Value = Math.Round(Value - Step, 4);

        if (GetTemplateChild("PART_Increase") is RepeatButton inc)
            inc.Click += (_, _) => Value = Math.Round(Value + Step, 4);

        if (_textBox is not null)
        {
            _textBox.LostFocus += (_, _) => CommitText();
            _textBox.KeyDown += (_, e) =>
            {
                if (e.Key == Key.Enter) { CommitText(); e.Handled = true; }
                else if (e.Key == Key.Up) { Value = Math.Round(Value + Step, 4); e.Handled = true; }
                else if (e.Key == Key.Down) { Value = Math.Round(Value - Step, 4); e.Handled = true; }
            };
        }

        MouseWheel += (_, e) =>
        {
            Value = Math.Round(Value + (e.Delta > 0 ? Step : -Step), 4);
            e.Handled = true;
        };

        RefreshText();
    }

    private void CommitText()
    {
        if (_textBox is null) return;
        string raw = _textBox.Text.Replace(Suffix, string.Empty).Trim();
        if (double.TryParse(raw, NumberStyles.Float, CultureInfo.CurrentCulture, out double parsed) ||
            double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out parsed))
        {
            Value = parsed;
        }
        RefreshText();
    }

    private void RefreshText()
    {
        if (_textBox is null) return;
        _textBox.Text = Value.ToString(StringFormat, CultureInfo.CurrentCulture) + Suffix;
    }
}
