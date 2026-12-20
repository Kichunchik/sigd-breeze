# Sidg.Breeze.Wpf

Lightweight, **zero-dependency** KDE Plasma 6 (**Breeze Dark & Breeze Light**) UI toolkit and custom DWM window library for **.NET 10 WPF**.

> **RU:** Лёгкая, полностью портативная библиотека UI-компонентов и кастомных окон в стиле **KDE Plasma 6 (Breeze Dark & Breeze Light)** для **.NET 10 WPF** без единого стороннего NuGet-пакета.

![Breeze Dark — Sidg.Demo](site/assets/breeze-dark.png)

## Try it

- **Web demo:** open `site/index.html` in a browser after cloning the repository. The interactive preview works offline.
- **Windows:** download the [starter project](site/downloads/Sidg.Hello.zip), extract it, and run `dotnet run` from `Sidg.Hello` with the .NET 10 SDK installed.
- **Library:** [Sidg.Breeze.Wpf.1.0.0.nupkg](site/downloads/Sidg.Breeze.Wpf.1.0.0.nupkg).

## Structure

- **`src/Sidg.Breeze.Wpf/`** — reusable WPF control & theming library (packable as `Sidg.Breeze.Wpf.1.0.0.nupkg`).
- **`src/Sidg.Demo/`** — interactive demo app where every control affects the real window, theme, fonts, Wobbly Windows physics, window animations, and portable `kdeglobals.json`.

## Features

- **BreezeWindow** — frameless window with Win32 `WM_GETMINMAXINFO` maximize fix (handles multi-monitor + auto-hide taskbar without hiding the titlebar), Windows 11 rounded corners (disabled when maximized), inactive-window dimming like KWin, and live **Left (macOS circles)** / **Right (classic KDE)** titlebar buttons.
- **Wobbly Windows (KWin-style physics)** — real damped spring-harmonic oscillator (`WobblyController`) driven by actual drag velocity (`skew + squash + inertia lag`), auto-sleeping at rest (0% idle CPU/GPU), with adjustable intensity and a test button.
- **Smooth Window Animations** — custom animated transitions for **Minimize** (scale down + slide + fade), **Restore from Minimized**, and **Maximize / Restore** (`Zoom + Fade`).
- **BreezeThemeManager** — instant live switching between **Breeze Dark** and **Breeze Light**, dynamic accent derivation (`Hover`, `Pressed`, `Soft`, `Focus`, `Inactive`, `ContrastText`), live font scaling (`0.85x–1.30x`), animation speed multiplier (`0.0x–2.0x`) respecting `SystemParameters.ClientAreaAnimation`, and **strictly portable** JSON persistence (`kdeglobals.json` next to the `.exe`).
- **Kirigami-style controls** — `BreezeDialog` (`ShowMessage`, `ShowConfirm`, `ShowInput`, `ShowCustom` — modal & non-modal standalone windows), `FormCard`, `FormRow`, `BreezeSwitch` (accurate initial checked state), `InlineMessage`, `PageStack` (with Back history & directional transitions), `SearchField`, `SpinBox`, `OverlaySheet`, `NotificationToast`, plus Breeze styles for `Button`, `CheckBox`, `RadioButton`, `Slider`, `TextBox`, `PasswordBox`, `ComboBox`, `TabControl`, `ListBox`, `TreeView`, `ContextMenu`, `ToolTip`, `ProgressBar`, and `ScrollBar`.
- **Keyboard shortcuts** — `Ctrl+F` (search), `Esc` (close OverlaySheet / clear search), `Alt+Left` (PageStack back), native `Win+Arrows` Aero Snap.

## Build & Pack

```powershell
dotnet build Sidg.slnx -c Release
dotnet run --project src\Sidg.Demo\Sidg.Demo.csproj -c Release
dotnet pack src\Sidg.Breeze.Wpf\Sidg.Breeze.Wpf.csproj -c Release -o artifacts
```

## License

See [LICENSE](LICENSE) for the terms, including the visible attribution requirement for distributed applications. Noto Sans is distributed under the [SIL Open Font License](site/assets/fonts/OFL-noto.txt).
