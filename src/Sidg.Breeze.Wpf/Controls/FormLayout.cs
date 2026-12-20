using System.Windows;
using System.Windows.Controls;

namespace Sidg.Breeze.Wpf.Controls;

/// <summary>
/// Kirigami-style grouped settings card containing FormRow children.
/// </summary>
public class FormCard : ItemsControl
{
    static FormCard()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(FormCard),
            new FrameworkPropertyMetadata(typeof(FormCard)));
    }

    public static readonly DependencyProperty HeaderProperty =
        DependencyProperty.Register(nameof(Header), typeof(string), typeof(FormCard),
            new PropertyMetadata(string.Empty));

    public string Header
    {
        get => (string)GetValue(HeaderProperty);
        set => SetValue(HeaderProperty, value);
    }
}

/// <summary>
/// Kirigami FormLayout row with Title, Description, optional Breeze icon geometry,
/// and right-aligned control Content.
/// </summary>
public class FormRow : ContentControl
{
    static FormRow()
    {
        DefaultStyleKeyProperty.OverrideMetadata(
            typeof(FormRow),
            new FrameworkPropertyMetadata(typeof(FormRow)));
    }

    public static readonly DependencyProperty TitleProperty =
        DependencyProperty.Register(nameof(Title), typeof(string), typeof(FormRow),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty DescriptionProperty =
        DependencyProperty.Register(nameof(Description), typeof(string), typeof(FormRow),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty ShowSeparatorProperty =
        DependencyProperty.Register(nameof(ShowSeparator), typeof(bool), typeof(FormRow),
            new PropertyMetadata(true));

    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string Description
    {
        get => (string)GetValue(DescriptionProperty);
        set => SetValue(DescriptionProperty, value);
    }

    public bool ShowSeparator
    {
        get => (bool)GetValue(ShowSeparatorProperty);
        set => SetValue(ShowSeparatorProperty, value);
    }
}
