using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Sidg.Breeze.Wpf.Theming;

namespace Sidg.Breeze.Wpf.Controls;

public enum BreezeDialogResult
{
    None,
    Ok,
    Cancel,
    Yes,
    No
}

public enum BreezeDialogButtons
{
    Ok,
    OkCancel,
    YesNo,
    YesNoCancel
}

/// <summary>
/// Real standalone KDE Plasma 6 Breeze dialog window (inherits BreezeWindow, so it gets
/// custom circular buttons, live Dark/Light theme, Wobbly Windows, and smooth open/close animations).
/// Provides static KMessageBox-style helpers: ShowMessage, ShowConfirm, ShowInput, ShowCustom.
/// </summary>
public class BreezeDialog : BreezeWindow
{
    private TextBox? _inputBox;
    private bool _closingAnimated;

    public BreezeDialogResult Result { get; private set; } = BreezeDialogResult.None;
    public string InputValue => _inputBox?.Text ?? InputText;

    public static readonly DependencyProperty MessageProperty =
        DependencyProperty.Register(nameof(Message), typeof(string), typeof(BreezeDialog),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty DetailsProperty =
        DependencyProperty.Register(nameof(Details), typeof(string), typeof(BreezeDialog),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty MessageTypeProperty =
        DependencyProperty.Register(nameof(MessageType), typeof(BreezeMessageType), typeof(BreezeDialog),
            new PropertyMetadata(BreezeMessageType.Info));

    public static readonly DependencyProperty IsInputModeProperty =
        DependencyProperty.Register(nameof(IsInputMode), typeof(bool), typeof(BreezeDialog),
            new PropertyMetadata(false));

    public static readonly DependencyProperty InputTextProperty =
        DependencyProperty.Register(nameof(InputText), typeof(string), typeof(BreezeDialog),
            new FrameworkPropertyMetadata(string.Empty, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    public static readonly DependencyProperty InputPlaceholderProperty =
        DependencyProperty.Register(nameof(InputPlaceholder), typeof(string), typeof(BreezeDialog),
            new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty CustomContentProperty =
        DependencyProperty.Register(nameof(CustomContent), typeof(object), typeof(BreezeDialog),
            new PropertyMetadata(null));

    public static readonly DependencyProperty IsDangerActionProperty =
        DependencyProperty.Register(nameof(IsDangerAction), typeof(bool), typeof(BreezeDialog),
            new PropertyMetadata(false));

    public string Message
    {
        get => (string)GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
    }

    public string Details
    {
        get => (string)GetValue(DetailsProperty);
        set => SetValue(DetailsProperty, value);
    }

    public BreezeMessageType MessageType
    {
        get => (BreezeMessageType)GetValue(MessageTypeProperty);
        set => SetValue(MessageTypeProperty, value);
    }

    public bool IsInputMode
    {
        get => (bool)GetValue(IsInputModeProperty);
        set => SetValue(IsInputModeProperty, value);
    }

    public string InputText
    {
        get => (string)GetValue(InputTextProperty);
        set => SetValue(InputTextProperty, value);
    }

    public string InputPlaceholder
    {
        get => (string)GetValue(InputPlaceholderProperty);
        set => SetValue(InputPlaceholderProperty, value);
    }

    public object? CustomContent
    {
        get => GetValue(CustomContentProperty);
        set => SetValue(CustomContentProperty, value);
    }

    public bool IsDangerAction
    {
        get => (bool)GetValue(IsDangerActionProperty);
        set => SetValue(IsDangerActionProperty, value);
    }

    public BreezeDialog()
    {
        TitleBarHeight = 36;
        ResizeMode = ResizeMode.NoResize;
        SizeToContent = SizeToContent.Height;
        Width = 440;
        MinWidth = 360;
        ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;

        var mgr = BreezeThemeManager.Current;
        TitleBarButtonsSide = mgr.ButtonsSide;
        IsWobblyEnabled = mgr.WobblyWindows;
        WobblyIntensity = mgr.WobblyIntensity;
        AreWindowAnimationsEnabled = mgr.WindowAnimations;

        Loaded += OnDialogLoaded;
        PreviewKeyDown += OnDialogKeyDown;
    }

    private void OnDialogLoaded(object sender, RoutedEventArgs e)
    {
        if (IsInputMode && _inputBox is not null)
        {
            _inputBox.Focus();
            _inputBox.SelectAll();
        }

        if (AreWindowAnimationsEnabled && BreezeThemeManager.Current.AreAnimationsEnabled &&
            GetTemplateChild("PART_AnimFrame") is FrameworkElement frame &&
            GetTemplateChild("PART_AnimScale") is ScaleTransform scale)
        {
            var dur = BreezeThemeManager.Current.ScaleDuration(190);
            var ease = new BackEase { Amplitude = 0.2, EasingMode = EasingMode.EaseOut };
            frame.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, dur));
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.92, 1.0, dur) { EasingFunction = ease });
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.92, 1.0, dur) { EasingFunction = ease });
        }
    }

    private void OnDialogKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            CloseWithResult(BreezeDialogResult.Cancel);
            e.Handled = true;
        }
    }

    public void CloseWithResult(BreezeDialogResult result)
    {
        if (_closingAnimated) return;
        Result = result;

        if (!AreWindowAnimationsEnabled || !BreezeThemeManager.Current.AreAnimationsEnabled ||
            GetTemplateChild("PART_AnimFrame") is not FrameworkElement frame ||
            GetTemplateChild("PART_AnimScale") is not ScaleTransform scale)
        {
            Close();
            return;
        }

        _closingAnimated = true;
        var dur = BreezeThemeManager.Current.ScaleDuration(130);
        var fade = new DoubleAnimation(1, 0, dur) { EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn } };
        fade.Completed += (_, _) => Close();
        frame.BeginAnimation(OpacityProperty, fade);
        scale.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(1.0, 0.94, dur));
        scale.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(1.0, 0.94, dur));
    }

    private void BuildBody(
        BreezeDialogButtons buttons,
        string? primaryText,
        string? secondaryText,
        string? cancelText)
    {
        var outer = new StackPanel { Margin = new Thickness(18, 16, 18, 16) };

        // Top row: Icon + Message + Details
        var topRow = new Grid();
        topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var (iconKey, colorKey) = MessageType switch
        {
            BreezeMessageType.Positive => ("Breeze.Icon.CheckCircle", "Breeze.Positive"),
            BreezeMessageType.Warning => ("Breeze.Icon.Warning", "Breeze.Warning"),
            BreezeMessageType.Error => ("Breeze.Icon.Error", "Breeze.Danger"),
            _ => ("Breeze.Icon.Info", "Breeze.Info")
        };

        var iconBorder = new Border
        {
            Width = 36,
            Height = 36,
            CornerRadius = new CornerRadius(18),
            Margin = new Thickness(0, 0, 14, 0),
            VerticalAlignment = VerticalAlignment.Top
        };
        iconBorder.SetResourceReference(Border.BackgroundProperty, colorKey + "Soft");

        var iconPath = new System.Windows.Shapes.Path
        {
            StrokeThickness = 1.6,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round,
            Fill = Brushes.Transparent,
            Width = 18,
            Height = 18,
            Stretch = Stretch.Uniform,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        iconPath.SetResourceReference(System.Windows.Shapes.Path.DataProperty, iconKey);
        iconPath.SetResourceReference(System.Windows.Shapes.Shape.StrokeProperty, colorKey);
        iconBorder.Child = iconPath;

        Grid.SetColumn(iconBorder, 0);
        topRow.Children.Add(iconBorder);

        var textStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        if (!string.IsNullOrEmpty(Message))
        {
            var msgBlock = new TextBlock
            {
                Text = Message,
                TextWrapping = TextWrapping.Wrap,
                FontWeight = FontWeights.SemiBold
            };
            msgBlock.SetResourceReference(TextBlock.FontSizeProperty, "Breeze.FontSizeSubtitle");
            msgBlock.SetResourceReference(TextBlock.ForegroundProperty, "Breeze.TextPrimary");
            textStack.Children.Add(msgBlock);
        }

        if (!string.IsNullOrEmpty(Details))
        {
            var detBlock = new TextBlock
            {
                Text = Details,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 5, 0, 0)
            };
            detBlock.SetResourceReference(TextBlock.FontSizeProperty, "Breeze.FontSizeSmall");
            detBlock.SetResourceReference(TextBlock.ForegroundProperty, "Breeze.TextSecondary");
            textStack.Children.Add(detBlock);
        }

        Grid.SetColumn(textStack, 1);
        topRow.Children.Add(textStack);
        outer.Children.Add(topRow);

        // Optional Input TextBox
        if (IsInputMode)
        {
            var inputGrid = new Grid { Margin = new Thickness(0, 14, 0, 0) };
            _inputBox = new TextBox { Text = InputText };
            _inputBox.TextChanged += (_, _) => InputText = _inputBox.Text;
            _inputBox.KeyDown += (_, e) =>
            {
                if (e.Key == Key.Enter)
                {
                    CloseWithResult(BreezeDialogResult.Ok);
                    e.Handled = true;
                }
            };
            inputGrid.Children.Add(_inputBox);

            if (!string.IsNullOrEmpty(InputPlaceholder))
            {
                var placeholder = new TextBlock
                {
                    Text = InputPlaceholder,
                    Margin = new Thickness(10, 0, 10, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    IsHitTestVisible = false,
                    Visibility = string.IsNullOrEmpty(InputText) ? Visibility.Visible : Visibility.Collapsed
                };
                placeholder.SetResourceReference(TextBlock.FontSizeProperty, "Breeze.FontSizeSmall");
                placeholder.SetResourceReference(TextBlock.ForegroundProperty, "Breeze.TextMuted");
                _inputBox.TextChanged += (_, _) =>
                    placeholder.Visibility = string.IsNullOrEmpty(_inputBox.Text) ? Visibility.Visible : Visibility.Collapsed;
                inputGrid.Children.Add(placeholder);
            }

            outer.Children.Add(inputGrid);
        }

        // Optional Custom Content
        if (CustomContent is not null)
        {
            outer.Children.Add(new ContentPresenter
            {
                Content = CustomContent,
                Margin = new Thickness(0, 14, 0, 0)
            });
        }

        // Separator + Button Bar
        var sep = new Border
        {
            Height = 1,
            Margin = new Thickness(-18, 16, -18, 12)
        };
        sep.SetResourceReference(Border.BackgroundProperty, "Breeze.RowSeparator");
        outer.Children.Add(sep);

        var btnBar = new StackPanel
        {
            Orientation = Orientation.Horizontal,
            HorizontalAlignment = HorizontalAlignment.Right
        };

        Button MakeBtn(string text, BreezeDialogResult res, string? styleKey = null, bool isDefault = false)
        {
            var b = new Button
            {
                Content = text,
                MinWidth = 86,
                Margin = new Thickness(8, 0, 0, 0),
                IsDefault = isDefault
            };
            if (styleKey is not null)
                b.SetResourceReference(StyleProperty, styleKey);
            b.Click += (_, _) => CloseWithResult(res);
            return b;
        }

        string primaryStyle = IsDangerAction ? "Breeze.Button.Danger" : "Breeze.Button.Primary";

        switch (buttons)
        {
            case BreezeDialogButtons.Ok:
                btnBar.Children.Add(MakeBtn(primaryText ?? "ОК", BreezeDialogResult.Ok, primaryStyle, isDefault: true));
                break;

            case BreezeDialogButtons.OkCancel:
                btnBar.Children.Add(MakeBtn(cancelText ?? "Отмена", BreezeDialogResult.Cancel));
                btnBar.Children.Add(MakeBtn(primaryText ?? "ОК", BreezeDialogResult.Ok, primaryStyle, isDefault: true));
                break;

            case BreezeDialogButtons.YesNo:
                btnBar.Children.Add(MakeBtn(secondaryText ?? "Нет", BreezeDialogResult.No));
                btnBar.Children.Add(MakeBtn(primaryText ?? "Да", BreezeDialogResult.Yes, primaryStyle, isDefault: true));
                break;

            case BreezeDialogButtons.YesNoCancel:
                btnBar.Children.Add(MakeBtn(cancelText ?? "Отмена", BreezeDialogResult.Cancel));
                btnBar.Children.Add(MakeBtn(secondaryText ?? "Нет", BreezeDialogResult.No));
                btnBar.Children.Add(MakeBtn(primaryText ?? "Да", BreezeDialogResult.Yes, primaryStyle, isDefault: true));
                break;
        }

        outer.Children.Add(btnBar);
        Content = outer;
    }

    // ==================== STATIC FACTORY API ====================

    public static BreezeDialogResult ShowMessage(
        Window? owner,
        string title,
        string message,
        BreezeMessageType type = BreezeMessageType.Info,
        BreezeDialogButtons buttons = BreezeDialogButtons.Ok,
        string? details = null,
        string? primaryText = null,
        string? cancelText = null)
    {
        var dlg = new BreezeDialog
        {
            Owner = owner,
            Title = title,
            Message = message,
            Details = details ?? string.Empty,
            MessageType = type,
            WindowStartupLocation = owner is not null ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen
        };
        dlg.BuildBody(buttons, primaryText, secondaryText: null, cancelText);
        dlg.ShowDialog();
        return dlg.Result;
    }

    public static bool ShowConfirm(
        Window? owner,
        string title,
        string message,
        string? details = null,
        string confirmText = "Подтвердить",
        string cancelText = "Отмена",
        bool isDanger = false)
    {
        var dlg = new BreezeDialog
        {
            Owner = owner,
            Title = title,
            Message = message,
            Details = details ?? string.Empty,
            MessageType = isDanger ? BreezeMessageType.Warning : BreezeMessageType.Info,
            IsDangerAction = isDanger,
            WindowStartupLocation = owner is not null ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen
        };
        dlg.BuildBody(BreezeDialogButtons.YesNo, confirmText, cancelText, cancelText: null);
        dlg.ShowDialog();
        return dlg.Result == BreezeDialogResult.Yes;
    }

    public static string? ShowInput(
        Window? owner,
        string title,
        string message,
        string defaultValue = "",
        string placeholder = "Введите значение...",
        string okText = "ОК",
        string cancelText = "Отмена")
    {
        var dlg = new BreezeDialog
        {
            Owner = owner,
            Title = title,
            Message = message,
            MessageType = BreezeMessageType.Info,
            IsInputMode = true,
            InputText = defaultValue,
            InputPlaceholder = placeholder,
            WindowStartupLocation = owner is not null ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen
        };
        dlg.BuildBody(BreezeDialogButtons.OkCancel, okText, secondaryText: null, cancelText);
        dlg.ShowDialog();
        return dlg.Result == BreezeDialogResult.Ok ? dlg.InputValue : null;
    }

    public static BreezeDialogResult ShowCustom(
        Window? owner,
        string title,
        object customContent,
        string? message = null,
        BreezeDialogButtons buttons = BreezeDialogButtons.OkCancel,
        double width = 460,
        string? primaryText = null,
        string? cancelText = null,
        bool modal = true,
        BreezeMessageType messageType = BreezeMessageType.Info)
    {
        var dlg = new BreezeDialog
        {
            Owner = owner,
            Title = title,
            Message = message ?? string.Empty,
            CustomContent = customContent,
            Width = width,
            MessageType = messageType,
            WindowStartupLocation = owner is not null ? WindowStartupLocation.CenterOwner : WindowStartupLocation.CenterScreen
        };
        dlg.BuildBody(buttons, primaryText, secondaryText: null, cancelText);

        if (modal)
        {
            dlg.ShowDialog();
            return dlg.Result;
        }

        dlg.Show();
        return BreezeDialogResult.None;
    }
}
