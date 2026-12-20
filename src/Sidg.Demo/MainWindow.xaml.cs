using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Sidg.Breeze.Wpf.Controls;
using Sidg.Breeze.Wpf.Interop;
using Sidg.Breeze.Wpf.Theming;

namespace Sidg.Demo;

public partial class MainWindow : BreezeWindow
{
    private readonly BreezeThemeManager _theme = BreezeThemeManager.Current;
    private readonly List<(Button Nav, string Keywords, Func<UIElement> Builder)> _sections;
    private Button _activeNav;
    private bool _suppressUiEvents;

    // Live diagnostics references (updated dynamically)
    private TextBlock? _diagJsonBlock;
    private TextBlock? _diagWinStateBlock;
    private TextBlock? _diagActiveBlock;
    private TextBlock? _diagDpiBlock;
    private TextBlock? _diagWorkAreaBlock;
    private TextBlock? _diagAnimBlock;
    private TextBox? _customAccentBox;
    private Slider? _wobblySlider;
    private TextBlock? _wobblyLabel;

    public MainWindow()
    {
        InitializeComponent();

        _sections =
        [
            (NavAppearance, "оформление тема dark light акцент цвет wobbly желейные окна анимации сворачивание разворачивание кнопки шрифт", BuildAppearancePage),
            (NavControls, "компоненты api spinbox slider switch checkbox radio combobox tabs list tree toast sheet", BuildControlsPage),
            (NavNavigation, "навигация pagestack история назад вперёд переход", BuildNavigationPage),
            (NavConfig, "конфиг kdeglobals json диагностика dpi windows монитор", BuildConfigPage),
        ];

        _activeNav = NavAppearance;

        ApplyManagerStateToWindow();
        MainPageStack.ReplaceRoot(BuildAppearancePage(), animate: false);

        Loaded += (_, _) =>
        {
            MoveActivePill(NavAppearance, animate: false);
            UpdateLiveDiagnostics();
        };

        Activated += (_, _) => UpdateLiveDiagnostics();
        Deactivated += (_, _) => UpdateLiveDiagnostics();
        StateChanged += (_, _) => UpdateLiveDiagnostics();
        DpiChanged += (_, _) => UpdateLiveDiagnostics();
        _theme.ThemeChanged += (_, _) =>
        {
            ApplyManagerStateToWindow();
            RefreshJsonPreview();
        };
    }

    private void ApplyManagerStateToWindow()
    {
        TitleBarButtonsSide = _theme.ButtonsSide;
        IsWobblyEnabled = _theme.WobblyWindows;
        WobblyIntensity = _theme.WobblyIntensity;
        AreWindowAnimationsEnabled = _theme.WindowAnimations;
        RefreshDwm();
    }

    // ==================== KEYBOARD SHORTCUTS ====================
    private void Window_PreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.F && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
        {
            NavSearch.FocusSearch();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            if (DemoSheet.IsOpen)
            {
                DemoSheet.IsOpen = false;
                e.Handled = true;
            }
            else if (!string.IsNullOrEmpty(NavSearch.Text))
            {
                NavSearch.Text = string.Empty;
                e.Handled = true;
            }
        }
        else if (e.Key == Key.Left && (Keyboard.Modifiers & ModifierKeys.Alt) == ModifierKeys.Alt)
        {
            if (MainPageStack.GoBack())
            {
                StatusText.Text = "Навигация назад (Alt+←).";
                e.Handled = true;
            }
        }
    }

    // ==================== SIDEBAR NAVIGATION & GLIDING PILL ====================
    private void NavItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn) return;
        SelectSection(btn);
    }

    private void SelectSection(Button btn)
    {
        var section = _sections.FirstOrDefault(s => s.Nav == btn);
        if (section.Builder is null) return;

        foreach (var s in _sections)
            s.Nav.Tag = s.Nav == btn ? "Active" : null;

        _activeNav = btn;
        Subtitle = btn == NavAppearance ? "Оформление"
            : btn == NavControls ? "Компоненты API"
            : btn == NavNavigation ? "Навигация (PageStack)"
            : "Конфиг и диагностика";

        MoveActivePill(btn, animate: true);
        MainPageStack.ReplaceRoot(section.Builder(), animate: true);
        UpdateLiveDiagnostics();
    }

    private void MoveActivePill(Button target, bool animate)
    {
        if (!target.IsVisible || NavPanel.ActualHeight == 0) return;

        var pt = target.TranslatePoint(new Point(0, (target.ActualHeight - ActiveNavPill.Height) / 2), NavPanel);
        if (!animate || !_theme.AreAnimationsEnabled)
        {
            ActivePillY.BeginAnimation(TranslateTransform.YProperty, null);
            ActivePillY.Y = pt.Y;
            return;
        }

        var dur = _theme.ScaleDuration(220);
        ActivePillY.BeginAnimation(TranslateTransform.YProperty,
            new DoubleAnimation(pt.Y, dur)
            {
                EasingFunction = new BackEase { Amplitude = 0.22, EasingMode = EasingMode.EaseOut }
            });
    }

    private void NavSearch_TextChanged(object sender, string query)
    {
        string q = query.Trim().ToLowerInvariant();
        foreach (var (nav, keywords, _) in _sections)
        {
            bool match = string.IsNullOrEmpty(q) || keywords.Contains(q);
            nav.Visibility = match ? Visibility.Visible : Visibility.Collapsed;
        }
        Dispatcher.BeginInvoke(() => MoveActivePill(_activeNav, animate: false));
    }

    // ==================== PAGE 1: APPEARANCE (100% REAL SETTINGS) ====================
    private UIElement BuildAppearancePage()
    {
        _suppressUiEvents = true;
        var root = new StackPanel();
        root.Children.Add(MakeHeading("Оформление", "Все параметры ниже реально меняют текущее окно, тему, Wobbly-физику, анимации и сохраняются рядом с .exe."));

        // Card 1: Theme & Window Frame
        var themeCard = new FormCard { Header = "ТЕМА И ОКНО" };

        var themeCombo = new ComboBox { Width = 170 };
        themeCombo.Items.Add("Breeze Dark");
        themeCombo.Items.Add("Breeze Light");
        themeCombo.SelectedIndex = _theme.Theme == BreezeTheme.Dark ? 0 : 1;
        themeCombo.SelectionChanged += (_, _) =>
        {
            if (_suppressUiEvents) return;
            var next = themeCombo.SelectedIndex == 0 ? BreezeTheme.Dark : BreezeTheme.Light;
            _theme.SetTheme(next);
            Toast.Show($"Тема переключена на {(next == BreezeTheme.Dark ? "Breeze Dark" : "Breeze Light")}");
            UpdateStatus($"Тема: {next}");
        };
        themeCard.Items.Add(new FormRow
        {
            Title = "Цветовая схема",
            Description = "Мгновенное переключение breeze-dark.colors ↔ breeze-light.colors без перезапуска.",
            Content = themeCombo
        });

        var buttonsCombo = new ComboBox { Width = 220 };
        buttonsCombo.Items.Add("Слева (кругляши macOS)");
        buttonsCombo.Items.Add("Справа (классический KDE)");
        buttonsCombo.SelectedIndex = _theme.ButtonsSide == BreezeTitleBarButtonsSide.Left ? 0 : 1;
        buttonsCombo.SelectionChanged += (_, _) =>
        {
            if (_suppressUiEvents) return;
            var side = buttonsCombo.SelectedIndex == 0 ? BreezeTitleBarButtonsSide.Left : BreezeTitleBarButtonsSide.Right;
            _theme.SetButtonsSide(side);
            Toast.Show(side == BreezeTitleBarButtonsSide.Left ? "Кнопки слева (macOS)" : "Кнопки справа (KDE)");
        };
        themeCard.Items.Add(new FormRow
        {
            Title = "Расположение кнопок заголовка",
            Description = "Красный круг с чёрным × и два серых круга со стрелками вниз/вверх.",
            ShowSeparator = false,
            Content = buttonsCombo
        });

        root.Children.Add(themeCard);

        // Card 2: Real KWin-style Wobbly Windows & Window Animations
        var effectsCard = new FormCard { Header = "ЭФФЕКТЫ ОКНА (KWIN)" };

        var wobblySwitch = new BreezeSwitch { IsChecked = _theme.WobblyWindows };
        wobblySwitch.Click += (_, _) =>
        {
            bool on = wobblySwitch.IsChecked == true;
            _theme.SetWobblyWindows(on);
            if (_wobblySlider is not null) _wobblySlider.IsEnabled = on;
            Toast.Show(on ? "Wobbly Windows включён — потащи за заголовок!" : "Wobbly Windows выключен");
        };
        effectsCard.Items.Add(new FormRow
        {
            Title = "Желейные окна (Wobbly Windows)",
            Description = "Настоящая пружинная физика (skew + squash + inertia lag) при перетаскивании окна.",
            Content = wobblySwitch
        });

        var wobblyPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        _wobblyLabel = new TextBlock { Width = 46, TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0), Text = $"{_theme.WobblyIntensity * 100:0}%" };
        _wobblySlider = new Slider
        {
            Width = 135,
            Minimum = 20,
            Maximum = 150,
            Value = _theme.WobblyIntensity * 100,
            IsEnabled = _theme.WobblyWindows,
            Margin = new Thickness(0, 0, 10, 0)
        };
        _wobblySlider.ValueChanged += (_, e) =>
        {
            if (_wobblyLabel is not null) _wobblyLabel.Text = $"{e.NewValue:0}%";
            if (_suppressUiEvents) return;
            _theme.SetWobblyIntensity(e.NewValue / 100.0);
        };
        var shakeBtn = new Button { Content = "Потрясти", ToolTip = "Запустить тестовый импульс Wobbly Windows" };
        shakeBtn.Click += (_, _) =>
        {
            TriggerWobbleTest();
            UpdateStatus("Тестовый импульс Wobbly Windows!");
        };
        wobblyPanel.Children.Add(_wobblyLabel);
        wobblyPanel.Children.Add(_wobblySlider);
        wobblyPanel.Children.Add(shakeBtn);
        effectsCard.Items.Add(new FormRow
        {
            Title = "Интенсивность Wobbly",
            Description = "Потащи окно за верхнюю панель или нажми «Потрясти».",
            Content = wobblyPanel
        });

        var winAnimSwitch = new BreezeSwitch { IsChecked = _theme.WindowAnimations };
        winAnimSwitch.Click += (_, _) =>
        {
            bool on = winAnimSwitch.IsChecked == true;
            _theme.SetWindowAnimations(on);
            Toast.Show(on ? "Анимации окна включены" : "Анимации окна выключены");
        };
        effectsCard.Items.Add(new FormRow
        {
            Title = "Анимации сворачивания и разворачивания",
            Description = "Плавный zoom/fade/slide при minimize, restore и maximize.",
            ShowSeparator = false,
            Content = winAnimSwitch
        });

        root.Children.Add(effectsCard);

        // Card 2: Accent Color (live derivation!)
        var accentCard = new FormCard { Header = "АКЦЕНТНЫЙ ЦВЕТ" };
        var swatchPanel = new WrapPanel { Margin = new Thickness(0, 0, 0, 2) };
        string[] presets = ["#3DAEE9", "#1CDC9A", "#9B59B6", "#DA4453", "#F67400", "#27AE60", "#E93D58", "#6C8EBF"];
        foreach (var hex in presets)
        {
            var c = BreezeColorUtils.ParseHex(hex, Colors.DeepSkyBlue);
            var btn = new Button { Width = 28, Height = 28, Margin = new Thickness(0, 0, 8, 0), ToolTip = hex, Cursor = Cursors.Hand };
            var tpl = new ControlTemplate(typeof(Button));
            var ell = new FrameworkElementFactory(typeof(System.Windows.Shapes.Ellipse));
            ell.SetValue(System.Windows.Shapes.Shape.FillProperty, new SolidColorBrush(c));
            ell.SetValue(System.Windows.Shapes.Shape.StrokeProperty, new SolidColorBrush(Color.FromArgb(0x90, 0xFF, 0xFF, 0xFF)));
            ell.SetValue(System.Windows.Shapes.Shape.StrokeThicknessProperty, 1.3);
            tpl.VisualTree = ell;
            btn.Template = tpl;
            btn.Click += (_, _) =>
            {
                _theme.SetAccent(c);
                if (_customAccentBox is not null) _customAccentBox.Text = hex;
                Toast.Show($"Акцент: {hex} (Hover/Soft/Contrast пересчитаны)");
            };
            swatchPanel.Children.Add(btn);
        }
        accentCard.Items.Add(new FormRow
        {
            Title = "Пресеты Plasma",
            Description = "Hover, Pressed, Soft, Inactive и контрастный текст вычисляются автоматически.",
            Content = swatchPanel
        });

        var hexPanel = new StackPanel { Orientation = Orientation.Horizontal };
        _customAccentBox = new TextBox { Width = 104, Text = _theme.Config.AccentHex, Margin = new Thickness(0, 0, 8, 0) };
        var applyHexBtn = new Button { Content = "Применить" };
        applyHexBtn.Click += (_, _) =>
        {
            var parsed = BreezeColorUtils.ParseHex(_customAccentBox.Text, Colors.Transparent);
            if (parsed == Colors.Transparent)
            {
                Toast.Show("Неверный Hex-формат (нужно #RRGGBB)", BreezeMessageType.Error);
                return;
            }
            _theme.SetAccent(parsed);
            Toast.Show($"Применён кастомный акцент {BreezeColorUtils.ToHex(parsed)}", BreezeMessageType.Positive);
        };
        hexPanel.Children.Add(_customAccentBox);
        hexPanel.Children.Add(applyHexBtn);
        accentCard.Items.Add(new FormRow
        {
            Title = "Свой Hex-цвет",
            Description = "Например: #E95420 или #00B4D8.",
            ShowSeparator = false,
            Content = hexPanel
        });
        root.Children.Add(accentCard);

        // Card 3: Typography & Animation Speed
        var motionCard = new FormCard { Header = "МАСШТАБ ШРИФТА И АНИМАЦИИ" };

        var fontPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var fontLabel = new TextBlock { Width = 44, TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0), Text = $"{_theme.FontScale:0.00}x" };
        var fontSlider = new Slider { Width = 150, Minimum = 0.85, Maximum = 1.30, Value = _theme.FontScale };
        fontSlider.ValueChanged += (_, e) =>
        {
            fontLabel.Text = $"{e.NewValue:0.00}x";
            if (_suppressUiEvents) return;
            _theme.SetFontScale(e.NewValue);
        };
        fontPanel.Children.Add(fontLabel);
        fontPanel.Children.Add(fontSlider);
        motionCard.Items.Add(new FormRow
        {
            Title = "Масштаб шрифта",
            Description = "Живой пересчёт всех типографических токенов (0.85x – 1.30x).",
            Content = fontPanel
        });

        var animPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        var animLabel = new TextBlock { Width = 44, TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0), Text = _theme.AnimationSpeed <= 0.01 ? "Выкл" : $"{_theme.AnimationSpeed:0.0}x" };
        var animSlider = new Slider { Width = 150, Minimum = 0.0, Maximum = 2.0, Value = _theme.AnimationSpeed, TickFrequency = 0.1, IsSnapToTickEnabled = true };
        animSlider.ValueChanged += (_, e) =>
        {
            animLabel.Text = e.NewValue <= 0.01 ? "Выкл" : $"{e.NewValue:0.0}x";
            if (_suppressUiEvents) return;
            _theme.SetAnimationSpeed(e.NewValue);
            UpdateStatus($"Скорость анимаций: {animLabel.Text}");
        };
        animPanel.Children.Add(animLabel);
        animPanel.Children.Add(animSlider);
        motionCard.Items.Add(new FormRow
        {
            Title = "Скорость анимаций",
            Description = "0x — мгновенно, 1.0x — норма, 2.0x — вдвое быстрее.",
            Content = animPanel
        });

        var sysAnimSwitch = new BreezeSwitch { IsChecked = _theme.RespectSystemAnimations };
        sysAnimSwitch.Click += (_, _) =>
        {
            _theme.SetRespectSystemAnimations(sysAnimSwitch.IsChecked == true);
            UpdateStatus($"Уважать системную настройку анимаций Windows: {sysAnimSwitch.IsChecked == true}");
        };
        motionCard.Items.Add(new FormRow
        {
            Title = "Учитывать настройку анимаций Windows",
            Description = $"Сейчас SystemParameters.ClientAreaAnimation = {SystemParameters.ClientAreaAnimation}",
            ShowSeparator = false,
            Content = sysAnimSwitch
        });

        root.Children.Add(motionCard);
        _suppressUiEvents = false;
        return root;
    }

    // ==================== PAGE 2: FULL COMPONENT API GALLERY ====================
    private UIElement BuildControlsPage()
    {
        var root = new StackPanel();
        root.Children.Add(MakeHeading("Компоненты API", "Все кастомные и стандартные контролы Sidg.Breeze.Wpf с живой обратной связью."));

        var demoCard = new FormCard { Header = "ВВОД И ЗНАЧЕНИЯ (СВЯЗАНЫ МЕЖДУ СОБОЙ)" };
        var progress = new ProgressBar { Minimum = 0, Maximum = 100, Value = 64, Width = 220 };
        var spinBox = new SpinBox { Minimum = 0, Maximum = 100, Step = 5, Value = 64, Suffix = "%", Width = 140 };
        var slider = new Slider { Minimum = 0, Maximum = 100, Value = 64, Width = 200 };

        bool syncLock = false;
        void Sync(double v)
        {
            if (syncLock) return;
            syncLock = true;
            spinBox.Value = v;
            slider.Value = v;
            progress.Value = v;
            UpdateStatus($"Связанное значение: {v:0}%");
            syncLock = false;
        }
        spinBox.ValueChanged += (_, v) => Sync(v);
        slider.ValueChanged += (_, e) => Sync(e.NewValue);

        demoCard.Items.Add(new FormRow { Title = "SpinBox", Description = "Поддерживает колёсико мыши, стрелки ↑/↓ и ручной ввод.", Content = spinBox });
        demoCard.Items.Add(new FormRow { Title = "Slider", Description = "4px Breeze-трек с теневым бегунком и hover-ореолом.", Content = slider });
        demoCard.Items.Add(new FormRow { Title = "ProgressBar", Description = "Автоматически повторяет значение SpinBox и Slider.", Content = progress });
        demoCard.Items.Add(new FormRow
        {
            Title = "Indeterminate ProgressBar",
            Description = "Непрерывный индикатор ожидания.",
            ShowSeparator = false,
            Content = new ProgressBar { IsIndeterminate = true, Width = 220 }
        });
        root.Children.Add(demoCard);

        // Switches / Checks / Radios
        var choiceCard = new FormCard { Header = "ПЕРЕКЛЮЧАТЕЛИ И ВЫБОР" };
        var swOn = new BreezeSwitch { IsChecked = true };
        swOn.Click += (_, _) => UpdateStatus($"BreezeSwitch: {(swOn.IsChecked == true ? "Вкл" : "Выкл")}");
        choiceCard.Items.Add(new FormRow { Title = "BreezeSwitch (старт = ВКЛ)", Description = "Гарантированно рисуется в правильной позиции сразу при открытии страницы.", Content = swOn });

        var checksPanel = new StackPanel { Orientation = Orientation.Horizontal };
        checksPanel.Children.Add(new CheckBox { Content = "Включён", IsChecked = true, Margin = new Thickness(0, 0, 14, 0) });
        checksPanel.Children.Add(new CheckBox { Content = "Частично", IsThreeState = true, IsChecked = null, Margin = new Thickness(0, 0, 14, 0) });
        checksPanel.Children.Add(new CheckBox { Content = "Выкл", IsChecked = false });
        choiceCard.Items.Add(new FormRow { Title = "CheckBox (3 состояния)", Content = checksPanel });

        var radioPanel = new StackPanel { Orientation = Orientation.Horizontal };
        radioPanel.Children.Add(new RadioButton { Content = "Вариант A", GroupName = "DemoR", IsChecked = true, Margin = new Thickness(0, 0, 14, 0) });
        radioPanel.Children.Add(new RadioButton { Content = "Вариант B", GroupName = "DemoR" });
        choiceCard.Items.Add(new FormRow { Title = "RadioButton", ShowSeparator = false, Content = radioPanel });
        root.Children.Add(choiceCard);

        // Buttons, ContextMenu, ToolTip, InlineMessage & OverlaySheet triggers
        var actionCard = new FormCard { Header = "КНОПКИ, СООБЩЕНИЯ И OVERLAYSHEET" };
        var msgPreview = new InlineMessage { MessageType = BreezeMessageType.Info, Title = "InlineMessage", Text = "Нажми на одну из кнопок ниже, чтобы сменить тип сообщения.", IsClosable = true, Margin = new Thickness(16, 12, 16, 4) };

        var btnRow = new WrapPanel { Margin = new Thickness(0, 0, 0, 0) };
        var infoBtn = new Button { Content = "Info", Margin = new Thickness(0, 0, 6, 0), ToolTip = "Показать Info InlineMessage" };
        var okBtn = new Button { Style = (Style)FindResource("Breeze.Button.Primary"), Content = "Positive", Margin = new Thickness(0, 0, 6, 0) };
        var warnBtn = new Button { Style = (Style)FindResource("Breeze.Button.Flat"), Content = "Warning", Margin = new Thickness(0, 0, 6, 0) };
        var errBtn = new Button { Style = (Style)FindResource("Breeze.Button.Danger"), Content = "Error", Margin = new Thickness(0, 0, 6, 0) };

        infoBtn.Click += (_, _) => { msgPreview.IsOpen = true; msgPreview.MessageType = BreezeMessageType.Info; msgPreview.Title = "Информация"; msgPreview.Text = "Обычное уведомление уровня Info."; };
        okBtn.Click += (_, _) => { msgPreview.IsOpen = true; msgPreview.MessageType = BreezeMessageType.Positive; msgPreview.Title = "Успешно"; msgPreview.Text = "Действие выполнено без ошибок."; };
        warnBtn.Click += (_, _) => { msgPreview.IsOpen = true; msgPreview.MessageType = BreezeMessageType.Warning; msgPreview.Title = "Внимание"; msgPreview.Text = "Проверь параметры перед сохранением."; };
        errBtn.Click += (_, _) => { msgPreview.IsOpen = true; msgPreview.MessageType = BreezeMessageType.Error; msgPreview.Title = "Ошибка"; msgPreview.Text = "Тестовое сообщение об ошибке."; };

        btnRow.Children.Add(infoBtn);
        btnRow.Children.Add(okBtn);
        btnRow.Children.Add(warnBtn);
        btnRow.Children.Add(errBtn);

        actionCard.Items.Add(new FormRow { Title = "Типы InlineMessage", Description = "Переключаются вживую и закрываются на ×.", Content = btnRow });

        var openSheetBtn = new Button { Content = "Открыть OverlaySheet", ToolTip = "Модальный диалог поверх окна (закрывается по Esc)" };
        openSheetBtn.Click += (_, _) => DemoSheet.IsOpen = true;
        var ctxMenu = new ContextMenu();
        var mi1 = new MenuItem { Header = "Показать Toast", InputGestureText = "Info" };
        mi1.Click += (_, _) => Toast.Show("Выбрано из Breeze ContextMenu!");
        var mi2 = new MenuItem { Header = "Открыть OverlaySheet" };
        mi2.Click += (_, _) => DemoSheet.IsOpen = true;
        ctxMenu.Items.Add(mi1);
        ctxMenu.Items.Add(mi2);
        openSheetBtn.ContextMenu = ctxMenu;

        actionCard.Items.Add(new FormRow
        {
            Title = "OverlaySheet & ContextMenu",
            Description = "ЛКМ — открыть модальный диалог; ПКМ по кнопке — Breeze ContextMenu.",
            ShowSeparator = false,
            Content = openSheetBtn
        });
        root.Children.Add(actionCard);
        root.Children.Add(msgPreview);

        // Standalone BreezeDialog API windows (real separate OS windows with Wobbly + Breeze theme!)
        var dialogCard = new FormCard { Header = "ДИАЛОГОВЫЕ ОКНА (BREEZEDIALOG API)" };
        var dlgButtons = new WrapPanel();

        var dlgInfo = new Button { Content = "Инфо", Margin = new Thickness(0, 0, 6, 0) };
        dlgInfo.Click += (_, _) =>
        {
            var r = BreezeDialog.ShowMessage(
                this,
                "Информация",
                "Это настоящее отдельное окно BreezeDialog!",
                BreezeMessageType.Info,
                BreezeDialogButtons.Ok,
                "Поддерживает тему Dark/Light, круглые кнопки, Wobbly Windows и плавные анимации.");
            UpdateStatus($"BreezeDialog (Info) закрыт: {r}");
        };

        var dlgWarn = new Button { Content = "Подтверждение", Margin = new Thickness(0, 0, 6, 0) };
        dlgWarn.Click += (_, _) =>
        {
            bool confirmed = BreezeDialog.ShowConfirm(
                this,
                "Удалить тестовый элемент?",
                "Это действие можно отменить только вручную.",
                details: "Демонстрация Danger-подтверждения (Yes / No).",
                confirmText: "Удалить",
                cancelText: "Отмена",
                isDanger: true);
            Toast.Show(confirmed ? "Пользователь подтвердил: Да" : "Отменено: Нет",
                confirmed ? BreezeMessageType.Warning : BreezeMessageType.Info);
        };

        var dlgInput = new Button { Content = "Ввод текста", Margin = new Thickness(0, 0, 6, 0) };
        dlgInput.Click += (_, _) =>
        {
            var text = BreezeDialog.ShowInput(
                this,
                "Новое имя",
                "Введи название окна или профиля:",
                defaultValue: "Breeze Window",
                placeholder: "Например: Мой диалог");
            if (text is not null)
                Toast.Show($"Введено: «{text}»", BreezeMessageType.Positive);
            else
                UpdateStatus("Ввод текста отменён.");
        };

        var dlgCustom = new Button { Style = (Style)FindResource("Breeze.Button.Primary"), Content = "Своё окно" };
        dlgCustom.Click += (_, _) =>
        {
            var content = new StackPanel();
            var titleBox = new TextBox { Text = "Новое окно Breeze", Margin = new Thickness(0, 0, 0, 10) };
            var msgBox = new TextBox { Text = "Создано прямо через BreezeDialog.ShowCustom!", Margin = new Thickness(0, 0, 0, 10) };
            var typeCombo = new ComboBox { SelectedIndex = 0, Margin = new Thickness(0, 0, 0, 10) };
            typeCombo.Items.Add("Info");
            typeCombo.Items.Add("Positive");
            typeCombo.Items.Add("Warning");
            typeCombo.Items.Add("Error");
            var nonModalSwitch = new BreezeSwitch { Content = "Немодальное (можно таскать оба)", IsChecked = true, Margin = new Thickness(0, 4, 0, 0) };

            content.Children.Add(new TextBlock { Text = "Заголовок окна:", Margin = new Thickness(0, 0, 0, 4) });
            content.Children.Add(titleBox);
            content.Children.Add(new TextBlock { Text = "Текст сообщения:", Margin = new Thickness(0, 0, 0, 4) });
            content.Children.Add(msgBox);
            content.Children.Add(new TextBlock { Text = "Тип иконки:", Margin = new Thickness(0, 0, 0, 4) });
            content.Children.Add(typeCombo);
            content.Children.Add(nonModalSwitch);

            var res = BreezeDialog.ShowCustom(
                this,
                "Конструктор диалога",
                content,
                "Настрой и создай отдельное Breeze-окно:",
                BreezeDialogButtons.OkCancel,
                width: 440,
                primaryText: "Создать");

            if (res == BreezeDialogResult.Ok)
            {
                var msgType = (BreezeMessageType)typeCombo.SelectedIndex;
                var spawned = new TextBlock
                {
                    Text = "Потащи это окно за заголовок — работает Wobbly Windows и текущая тема Breeze!",
                    TextWrapping = TextWrapping.Wrap
                };
                spawned.SetResourceReference(TextBlock.ForegroundProperty, "Breeze.TextSecondary");

                BreezeDialog.ShowCustom(
                    nonModalSwitch.IsChecked == true ? null : this,
                    string.IsNullOrWhiteSpace(titleBox.Text) ? "Breeze Dialog" : titleBox.Text,
                    spawned,
                    msgBox.Text,
                    BreezeDialogButtons.Ok,
                    width: 420,
                    primaryText: "Понятно",
                    modal: nonModalSwitch.IsChecked != true,
                    messageType: msgType);

                Toast.Show($"Создано окно «{titleBox.Text}» ({msgType})", msgType);
            }
        };

        dlgButtons.Children.Add(dlgInfo);
        dlgButtons.Children.Add(dlgWarn);
        dlgButtons.Children.Add(dlgInput);
        dlgButtons.Children.Add(dlgCustom);

        dialogCard.Items.Add(new FormRow
        {
            Title = "Создание окон BreezeDialog",
            Description = "Отдельные окна с темой Breeze, анимациями, Wobbly-физикой, вводом и конструктором.",
            ShowSeparator = false,
            Content = dlgButtons
        });
        root.Children.Add(dialogCard);

        // TabControl + ListBox + TreeView
        var tabs = new TabControl { Margin = new Thickness(0, 6, 0, 0) };

        var list = new ListBox { Height = 132 };
        list.Items.Add("BreezeWindow (DWM + WM_GETMINMAXINFO)");
        list.Items.Add("BreezeThemeManager (Dark / Light / Accent)");
        list.Items.Add("FormCard / FormRow (Kirigami layout)");
        list.Items.Add("InlineMessage / OverlaySheet / NotificationToast");
        list.Items.Add("PageStack / SearchField / SpinBox / BreezeSwitch");
        list.SelectionChanged += (_, _) =>
        {
            if (list.SelectedItem is string s) UpdateStatus($"Выбрано в ListBox: {s}");
        };
        tabs.Items.Add(new TabItem { Header = "ListBox", Content = list });

        var tree = new TreeView { Height = 132 };
        var tRoot = new TreeViewItem { Header = "Sidg.Breeze.Wpf", IsExpanded = true };
        var tTheming = new TreeViewItem { Header = "Theming", IsExpanded = true };
        tTheming.Items.Add("BreezeThemeManager.cs");
        tTheming.Items.Add("BreezeConfig.cs");
        tTheming.Items.Add("BreezeColorUtils.cs");
        var tControls = new TreeViewItem { Header = "Controls", IsExpanded = true };
        tControls.Items.Add("BreezeWindow.cs");
        tControls.Items.Add("BreezeSwitch.cs");
        tControls.Items.Add("FormCard / FormRow / PageStack / SpinBox");
        tRoot.Items.Add(tTheming);
        tRoot.Items.Add(tControls);
        tree.Items.Add(tRoot);
        tabs.Items.Add(new TabItem { Header = "TreeView", Content = tree });

        var inputsPanel = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 10) };
        inputsPanel.Children.Add(new TextBox { Width = 220, Text = "Обычное поле ввода", Margin = new Thickness(0, 0, 12, 0) });
        inputsPanel.Children.Add(new PasswordBox { Width = 180, Password = "secret" });
        tabs.Items.Add(new TabItem { Header = "TextBox & PasswordBox", Content = inputsPanel });

        root.Children.Add(tabs);
        return root;
    }

    // ==================== PAGE 3: PAGESTACK DRILL-DOWN DEMO ====================
    private UIElement BuildNavigationPage() => BuildDrillPage(level: 1);

    private UIElement BuildDrillPage(int level)
    {
        var root = new StackPanel();
        root.Children.Add(MakeHeading($"PageStack — уровень {level}", "Реальная история переходов с направленной slide+fade анимацией (Alt+← чтобы вернуться)."));

        var card = new FormCard { Header = $"УРОВЕНЬ {level} В СТЕКЕ" };
        var navRow = new StackPanel { Orientation = Orientation.Horizontal };

        if (level > 1)
        {
            var backBtn = new Button { Content = "← Назад", Margin = new Thickness(0, 0, 8, 0) };
            backBtn.Click += (_, _) => MainPageStack.GoBack();
            navRow.Children.Add(backBtn);
        }

        var nextBtn = new Button { Style = (Style)FindResource("Breeze.Button.Primary"), Content = $"Открыть уровень {level + 1} →" };
        nextBtn.Click += (_, _) => MainPageStack.Push(BuildDrillPage(level + 1));
        navRow.Children.Add(nextBtn);

        card.Items.Add(new FormRow
        {
            Title = $"Текущая глубина: {level}",
            Description = level == 1 ? "Нажми кнопку справа, чтобы запушить новую страницу в стек." : "Нажми «← Назад» или Alt+← для обратного перехода.",
            ShowSeparator = false,
            Content = navRow
        });
        root.Children.Add(card);
        return root;
    }

    // ==================== PAGE 4: REAL CONFIG & DIAGNOSTICS ====================
    private UIElement BuildConfigPage()
    {
        var root = new StackPanel();
        root.Children.Add(MakeHeading("Конфигурация и диагностика", "Настоящий JSON-файл настроек (аналог kdeglobals) и реальные параметры текущего окна/монитора."));

        var diagCard = new FormCard { Header = "ЖИВАЯ ДИАГНОСТИКА ОКНА" };
        _diagWinStateBlock = new TextBlock { FontWeight = FontWeights.SemiBold };
        _diagActiveBlock = new TextBlock { FontWeight = FontWeights.SemiBold };
        _diagDpiBlock = new TextBlock { FontWeight = FontWeights.SemiBold };
        _diagWorkAreaBlock = new TextBlock { FontWeight = FontWeights.SemiBold };
        _diagAnimBlock = new TextBlock { FontWeight = FontWeights.SemiBold };

        diagCard.Items.Add(new FormRow { Title = "Windows Build", Description = NativeWindowHelper.IsWindows11OrGreater ? "Windows 11 DWM rounded corners поддерживаются" : "Windows 10 / legacy DWM", Content = new TextBlock { Text = NativeWindowHelper.WindowsBuild.ToString(), FontWeight = FontWeights.SemiBold } });
        diagCard.Items.Add(new FormRow { Title = "Состояние окна (WindowState)", Description = "Разверни окно на весь экран, чтобы проверить WM_GETMINMAXINFO.", Content = _diagWinStateBlock });
        diagCard.Items.Add(new FormRow { Title = "Активность (IsActive)", Description = "Кликни вне окна, чтобы увидеть приглушение заголовка как в KWin.", Content = _diagActiveBlock });
        diagCard.Items.Add(new FormRow { Title = "Масштаб DPI", Content = _diagDpiBlock });
        diagCard.Items.Add(new FormRow { Title = "Рабочая область монитора (rcWork)", Content = _diagWorkAreaBlock });
        diagCard.Items.Add(new FormRow { Title = "Анимации Windows (ClientAreaAnimation)", ShowSeparator = false, Content = _diagAnimBlock });
        root.Children.Add(diagCard);

        var fileCard = new FormCard { Header = "KDEGLOBALS.JSON" };
        var actions = new WrapPanel();
        var saveBtn = new Button { Style = (Style)FindResource("Breeze.Button.Primary"), Content = "Сохранить", Margin = new Thickness(0, 0, 6, 0) };
        saveBtn.Click += SaveConfig_Click;
        var reloadBtn = new Button { Content = "Перечитать", Margin = new Thickness(0, 0, 6, 0) };
        reloadBtn.Click += (_, _) =>
        {
            _theme.ReloadConfig();
            Toast.Show("Конфиг перечитан из kdeglobals.json", BreezeMessageType.Positive);
        };
        var openFolderBtn = new Button { Content = "Открыть папку" };
        openFolderBtn.Click += (_, _) =>
        {
            try
            {
                var dir = Path.GetDirectoryName(BreezeConfig.DefaultPath)!;
                Directory.CreateDirectory(dir);
                Process.Start(new ProcessStartInfo("explorer.exe", dir) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                Toast.Show(ex.Message, BreezeMessageType.Error);
            }
        };
        actions.Children.Add(saveBtn);
        actions.Children.Add(reloadBtn);
        actions.Children.Add(openFolderBtn);

        fileCard.Items.Add(new FormRow
        {
            Title = "Файл конфигурации",
            Description = BreezeConfig.DefaultPath,
            Content = actions
        });

        _diagJsonBlock = new TextBlock
        {
            FontFamily = (FontFamily)FindResource("Breeze.MonoFontFamily"),
            FontSize = 12,
            Foreground = (Brush)FindResource("Breeze.TextSecondary"),
            Text = _theme.Config.ToJson()
        };
        fileCard.Items.Add(new Border
        {
            Background = (Brush)FindResource("Breeze.InputBg"),
            BorderBrush = (Brush)FindResource("Breeze.BorderSubtle"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(6),
            Margin = new Thickness(16, 12, 16, 14),
            Padding = new Thickness(14, 10, 14, 10),
            Child = _diagJsonBlock
        });
        root.Children.Add(fileCard);

        UpdateLiveDiagnostics();
        return root;
    }

    private void UpdateLiveDiagnostics()
    {
        if (_diagWinStateBlock is not null) _diagWinStateBlock.Text = WindowState.ToString();
        if (_diagActiveBlock is not null) _diagActiveBlock.Text = IsActive ? "Active" : "Inactive";
        if (_diagDpiBlock is not null)
        {
            var dpi = VisualTreeHelper.GetDpi(this);
            _diagDpiBlock.Text = $"{dpi.DpiScaleX * 100:0}% ({dpi.PixelsPerInchX:0} DPI)";
        }
        if (_diagWorkAreaBlock is not null)
        {
            var wa = NativeWindowHelper.GetWorkAreaForWindow(this);
            _diagWorkAreaBlock.Text = $"{wa.Width:0} × {wa.Height:0} @ ({wa.Left:0}, {wa.Top:0})";
        }
        if (_diagAnimBlock is not null)
            _diagAnimBlock.Text = SystemParameters.ClientAreaAnimation ? "Включены" : "Отключены";

        RefreshJsonPreview();
    }

    private void RefreshJsonPreview()
    {
        if (_diagJsonBlock is not null)
            _diagJsonBlock.Text = _theme.Config.ToJson();
    }

    // ==================== FOOTER & SHEET ACTIONS ====================
    private void SaveConfig_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            _theme.SaveConfig();
            RefreshJsonPreview();
            Toast.Show("Сохранено в kdeglobals.json", BreezeMessageType.Positive);
            UpdateStatus($"Сохранено: {BreezeConfig.DefaultPath}");
        }
        catch (Exception ex)
        {
            Toast.Show($"Ошибка сохранения: {ex.Message}", BreezeMessageType.Error);
        }
    }

    private void ResetDefaults_Click(object sender, RoutedEventArgs e)
    {
        _theme.ResetDefaults();
        if (_activeNav == NavAppearance)
            MainPageStack.ReplaceRoot(BuildAppearancePage(), animate: true);
        Toast.Show("Настройки сброшены по умолчанию.");
        UpdateStatus("Сброшено к значениям Breeze Dark по умолчанию.");
    }

    private void CloseSheet_Click(object sender, RoutedEventArgs e) => DemoSheet.IsOpen = false;
    private void SheetToast_Click(object sender, RoutedEventArgs e) => Toast.Show("Привет из OverlaySheet!", BreezeMessageType.Info);

    private void UpdateStatus(string text) => StatusText.Text = text;

    private UIElement MakeHeading(string title, string subtitle)
    {
        var panel = new StackPanel { Margin = new Thickness(0, 0, 0, 20) };
        var h = new TextBlock { Text = title, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 4) };
        h.SetResourceReference(TextBlock.FontSizeProperty, "Breeze.FontSizeTitle");
        h.SetResourceReference(TextBlock.ForegroundProperty, "Breeze.TextPrimary");

        var s = new TextBlock { Text = subtitle, TextWrapping = TextWrapping.Wrap };
        s.SetResourceReference(TextBlock.FontSizeProperty, "Breeze.FontSizeBase");
        s.SetResourceReference(TextBlock.ForegroundProperty, "Breeze.TextSecondary");

        panel.Children.Add(h);
        panel.Children.Add(s);
        return panel;
    }
}
