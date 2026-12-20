using System.Windows;
using Sidg.Breeze.Wpf.Theming;

namespace Sidg.Demo;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        BreezeThemeManager.Current.Initialize(Resources, loadPersistedConfig: true);
    }
}
