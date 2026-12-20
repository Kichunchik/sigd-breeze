"use strict";

function openPanel(dialog) {
  if (!dialog.open) dialog.showModal();
}
all("[data-open]").forEach(button => button.addEventListener("click", () => {
  openPanel(document.getElementById(button.dataset.open));
}));
all("[data-dismiss]").forEach(button => button.addEventListener("click", () => {
  button.closest("dialog").close();
}));
all("dialog").forEach(panel => {
  panel.addEventListener("click", event => {
    if (event.target !== panel) return;
    const bounds = panel.getBoundingClientRect();
    if (event.clientX < bounds.left || event.clientX > bounds.right ||
        event.clientY < bounds.top || event.clientY > bounds.bottom) panel.close();
  });
});

const toast = one(".toast");
let toastTimeout;
function showToast(message) {
  clearTimeout(toastTimeout);
  one("span", toast).textContent = message;
  toast.classList.add("visible");
  toastTimeout = setTimeout(() => toast.classList.remove("visible"), 2400);
}
one("#notify").addEventListener("click", () => showToast("Уведомление от Sidg Breeze"));

const spin = one("#spin");
const slider = one("#spin-range");
function updateSpin(value) {
  const v = clamp(Math.round(value / 5) * 5, 0, 100);
  spin.value = slider.value = v;
  setRange(slider);
  one('[data-step="-5"]').disabled = v === 0;
  one('[data-step="5"]').disabled = v === 100;
}
slider.addEventListener("input", () => updateSpin(slider.valueAsNumber));
spin.addEventListener("change", () => updateSpin(spin.valueAsNumber || 0));
spin.addEventListener("keydown", event => { if (event.key === "Enter") spin.blur(); });
all("[data-step]").forEach(btn => btn.addEventListener("click", () =>
  updateSpin(Number(spin.value) + Number(btn.dataset.step))));

const pageButton = one("#page-next");
pageButton.addEventListener("click", () => {
  const next = pageButton.classList.toggle("back");
  one("span", pageButton).textContent = next ? "Страница 2" : "Страница 1";
  if (!isPaused()) pageButton.animate([
    { transform: `translateX(${next ? 28 : -28}px)`, opacity: .2 },
    { transform: "none", opacity: 1 }
  ], { duration: 260, easing: "ease-out" });
});

// All XAML snippets use the same prefix as the starter project.
const snippets = {
  BreezeSwitch: {
    text: "Переключатель наследует CheckBox. Начальное состояние задаётся свойством IsChecked.",
    code: () => `<b:BreezeSwitch IsChecked="${one("#live-switch").checked ? "True" : "False"}" />`
  },
  SpinBox: {
    text: "Поле поддерживает ручной ввод и клавиши со стрелками. Ползунок привязан к текущему значению.",
    code: () => `<StackPanel>
  <b:SpinBox x:Name="Amount" Step="5"
             Minimum="0" Maximum="100"
             Value="${slider.value}" />
  <Slider Minimum="0" Maximum="100"
          TickFrequency="5" IsSnapToTickEnabled="True"
          Value="{Binding Value, ElementName=Amount, Mode=TwoWay}" />
</StackPanel>`
  },
  SearchField: {
    text: "Текст доступен в свойстве Text. В обработчике события TextChanged можно отфильтровать ваш список.",
    code: () => `<b:SearchField x:Name="Search"
               Placeholder="Найти компонент" />`
  },
  NotificationToast: {
    text: "Поместите уведомление поверх содержимого. Пример создаёт его в C# после InitializeComponent, где Root — корневой Grid.",
    language: "C#",
    code: () => `using Sidg.Breeze.Wpf.Controls;
using Sidg.Breeze.Wpf.Theming;

// В конструкторе окна
var toast = new NotificationToast();
Root.Children.Add(toast);
Loaded += (_, _) => toast.Show(
    "Уведомление от Sidg Breeze",
    BreezeMessageType.Positive, 2400);`
  },
  PageStack: {
    text: "Push сохраняет предыдущую страницу в истории. GoBack возвращает её с обратной анимацией. Пример для окна с корневым Grid по имени Root.",
    language: "C#",
    code: () => `using System.Windows.Controls;
using Sidg.Breeze.Wpf.Controls;

// В конструкторе после InitializeComponent()
var pages = new PageStack();
var next = new Button { Content = "Страница 1 →" };
var back = new Button { Content = "← Страница 2" };
next.Click += (_, _) => pages.Push(back);
back.Click += (_, _) => pages.GoBack();
Root.Children.Add(pages);
pages.ReplaceRoot(next);`
  },
  OverlaySheet: {
    text: "Разместите панель последним элементом корневого Grid. Для открытия и закрытия достаточно поменять IsOpen.",
    code: () => `<b:OverlaySheet Header="Поверх окна" IsOpen="True">
  <TextBlock Text="Содержимое панели"
             TextWrapping="Wrap" />
</b:OverlaySheet>`
  }
};

// Tokenize only known examples. Using text nodes preserves angle brackets,
// whitespace and the exact code that is copied to the clipboard.
function showCode(element, code) {
  const tokens = /("[^"\n]*"|\/\/[^\n]*|#[^\n]*|<\/?[\w:.]+|\b(?:using|public|override|protected|void|var|new|class|partial|namespace|private|dotnet|Set-Location|base|this)\b)/g;
  const parts = code.split(tokens);
  const fragment = document.createDocumentFragment();
  parts.forEach((value, i) => {
    if (!(i % 2)) return fragment.append(value);
    const token = document.createElement("span");
    token.className = value.startsWith('"') ? "str" : /^(\/\/|#)/.test(value) ? "note" : "kw";
    token.textContent = value;
    fragment.append(token);
  });
  element.replaceChildren(fragment);
  element.parentElement.scrollTo(0, 0);
}
function showSnippet(name) {
  const snippet = snippets[name];
  one("#snippet-title").textContent = name;
  one("#snippet-info").textContent = snippet.text;
  one("#snippet-lang").textContent = snippet.language || "XAML";
  showCode(one("#snippet-code"), snippet.code());
  openPanel(one("#snippet"));
}
all("[data-snippet]").forEach(button => button.addEventListener("click", () => showSnippet(button.dataset.snippet)));

const search = one("#search");
const results = one("#results");
function filterComponents() {
  const query = search.value.trim().toLowerCase();
  results.replaceChildren();
  if (!query) return;
  const names = Object.keys(snippets).filter(name => name.toLowerCase().includes(query));
  if (names.length === 0) {
    const message = document.createElement("p");
    message.textContent = "Ничего не найдено";
    results.append(message);
  }
  names.forEach(name => {
    const entry = document.createElement("button");
    entry.textContent = name;
    entry.addEventListener("click", () => {
      search.value = name;
      search.focus({ preventScroll: true });
      results.replaceChildren();
      showSnippet(name);
    });
    results.append(entry);
  });
}
search.addEventListener("input", filterComponents);
search.addEventListener("click", filterComponents);
one(".search-demo").addEventListener("focusout", event => {
  if (!event.currentTarget.contains(event.relatedTarget)) results.replaceChildren();
});
one(".search-demo").addEventListener("keydown", event => {
  const entries = all("button", results);
  if (event.key === "Escape") {
    search.value = "";
    search.focus();
    results.replaceChildren();
  } else if (event.key === "Enter" && event.target === search && entries.length) {
    entries[0].click();
  } else if (["ArrowDown", "ArrowUp"].includes(event.key) && entries.length) {
    event.preventDefault();
    const next = entries.indexOf(event.target) + (event.key === "ArrowDown" ? 1 : -1);
    (entries[clamp(next, -1, entries.length - 1)] || search).focus();
  }
});

const instructions = {
  package: {
    file: "PowerShell",
    text: "Скачайте .nupkg и откройте PowerShell в папке с ним. Путь «..» указывает на локальный источник NuGet.",
    code: `dotnet new wpf -n Sidg.Hello -f net10.0
Set-Location Sidg.Hello
dotnet add package Sidg.Breeze.Wpf --version 1.0.0 --source ..`
  },
  resources: {
    file: "App.xaml",
    text: "Замените содержимое App.xaml. Словарь BreezeControls подключит стили к приложению.",
    code: `<Application x:Class="Sidg.Hello.App"
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    StartupUri="MainWindow.xaml">
  <Application.Resources>
    <ResourceDictionary>
      <ResourceDictionary.MergedDictionaries>
        <ResourceDictionary Source="pack://application:,,,/Sidg.Breeze.Wpf;component/Themes/BreezeControls.xaml"/>
      </ResourceDictionary.MergedDictionaries>
    </ResourceDictionary>
  </Application.Resources>
</Application>`
  },
  theme: {
    file: "App.xaml.cs",
    text: "Инициализируйте менеджер тем при запуске. По умолчанию он ищет kdeglobals.json рядом с .exe.",
    code: `using System.Windows;
using Sidg.Breeze.Wpf.Theming;

namespace Sidg.Hello;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        BreezeThemeManager.Current.Initialize(Resources);
    }
}`
  },
  xaml: {
    file: "MainWindow.xaml",
    text: "Замените обычный Window на BreezeWindow. Префикс b пригодится и для примеров из галереи.",
    code: `<b:BreezeWindow x:Class="Sidg.Hello.MainWindow"
    xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
    xmlns:b="clr-namespace:Sidg.Breeze.Wpf.Controls;assembly=Sidg.Breeze.Wpf"
    Title="Sidg Breeze" Width="600" Height="400"
    WindowStartupLocation="CenterScreen">
  <Grid x:Name="Root">
    <Button Content="Встряхнуть окно" Click="Shake"
            HorizontalAlignment="Center"
            VerticalAlignment="Center"
            Style="{StaticResource Breeze.Button.Primary}" />
  </Grid>
</b:BreezeWindow>`
  },
  launch: {
    file: "MainWindow.xaml.cs",
    text: "Обновите базовый класс в MainWindow.xaml.cs. Сохраните файлы и выполните dotnet run в папке Sidg.Hello.",
    code: `using System.Windows;
using Sidg.Breeze.Wpf.Controls;
using Sidg.Breeze.Wpf.Theming;

namespace Sidg.Hello;

public partial class MainWindow : BreezeWindow
{
    public MainWindow()
    {
        InitializeComponent();
        var settings = BreezeThemeManager.Current;
        TitleBarButtonsSide = settings.ButtonsSide;
        IsWobblyEnabled = settings.WobblyWindows;
        WobblyIntensity = settings.WobblyIntensity;
        AreWindowAnimationsEnabled = settings.WindowAnimations;
    }

    private void Shake(object sender, RoutedEventArgs e)
        => TriggerWobbleTest();
}`
  }
};
const stepButtons = all("[data-step-id]");
const nextStep = one("#next-instruction");
let currentStep = 0;
function selectInstruction(i) {
  currentStep = i;
  const entry = instructions[stepButtons[i].dataset.stepId];
  stepButtons.forEach((button, j) => button.setAttribute("aria-pressed", String(i === j)));
  one("#filename").textContent = entry.file;
  one("#step-description").textContent = entry.text;
  one("span", nextStep).textContent = i === stepButtons.length - 1 ? "К началу инструкции" : "Следующий шаг";
  showCode(one("#install-code"), entry.code);
}
stepButtons.forEach((btn, i) => btn.addEventListener("click", () => selectInstruction(i)));
nextStep.addEventListener("click", () => selectInstruction((currentStep + 1) % stepButtons.length));
selectInstruction(0);

all("[data-copy]").forEach(button => {
  let reset;
  const defaultLabel = button.innerHTML;
  button.addEventListener("click", async () => {
    const element = document.getElementById(button.dataset.copy);
    let copied = false;
    try {
      await navigator.clipboard.writeText(element.textContent);
      copied = true;
    } catch {
      const range = document.createRange();
      range.selectNodeContents(element);
      const selection = getSelection();
      selection.removeAllRanges();
      selection.addRange(range);
      try { copied = document.execCommand("copy"); } catch { /* Keep selection for Ctrl+C. */ }
      if (copied) selection.removeAllRanges();
    }
    button.textContent = copied ? "Скопировано" : "Нажмите Ctrl+C";
    clearTimeout(reset);
    reset = setTimeout(() => { button.innerHTML = defaultLabel; }, 1850);
  });
});
