using System.Windows;
using System.Windows.Controls;

namespace Sidg.Breeze.Wpf.Controls;

/// <summary>
/// Kirigami-style SearchField with search icon, placeholder text, and clear button.
/// </summary>
public class SearchField : Control
{
    private TextBox? _textBox;
    private Button? _clearBtn;
    private TextBlock? _placeholderBlock;

    static SearchField()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(SearchField),
            new FrameworkPropertyMetadata(typeof(SearchField)));
    }

    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(nameof(Text), typeof(string), typeof(SearchField),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnTextChanged));

    public static readonly DependencyProperty PlaceholderProperty =
        DependencyProperty.Register(nameof(Placeholder), typeof(string), typeof(SearchField),
            new PropertyMetadata("Поиск..."));

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public string Placeholder
    {
        get => (string)GetValue(PlaceholderProperty);
        set => SetValue(PlaceholderProperty, value);
    }

    public event EventHandler<string>? TextChanged;

    public void FocusSearch()
    {
        _textBox?.Focus();
        _textBox?.SelectAll();
    }

    public override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        _textBox = GetTemplateChild("PART_TextBox") as TextBox;
        _clearBtn = GetTemplateChild("PART_ClearButton") as Button;
        _placeholderBlock = GetTemplateChild("PART_Placeholder") as TextBlock;

        if (_textBox is not null)
        {
            _textBox.Text = Text;
            _textBox.TextChanged += (_, _) =>
            {
                if (Text != _textBox.Text)
                    Text = _textBox.Text;
                UpdateVisuals();
            };
        }

        if (_clearBtn is not null)
        {
            _clearBtn.Click += (_, _) =>
            {
                Text = string.Empty;
                _textBox?.Focus();
            };
        }

        UpdateVisuals();
    }

    private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is SearchField sf)
        {
            if (sf._textBox is not null && sf._textBox.Text != (string)e.NewValue)
                sf._textBox.Text = (string)e.NewValue;
            sf.UpdateVisuals();
            sf.TextChanged?.Invoke(sf, (string)e.NewValue);
        }
    }

    private void UpdateVisuals()
    {
        bool empty = string.IsNullOrEmpty(Text);
        if (_placeholderBlock is not null)
            _placeholderBlock.Visibility = empty ? Visibility.Visible : Visibility.Collapsed;
        if (_clearBtn is not null)
            _clearBtn.Visibility = empty ? Visibility.Collapsed : Visibility.Visible;
    }
}
