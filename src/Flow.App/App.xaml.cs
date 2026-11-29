using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Media;
using Flow.App.Controls;
using Flow.App.ViewModels;
using Flow.Infrastructure;
using Flow.Infrastructure.Data;
using Wpf.Ui.Appearance;

namespace Flow.App;

public partial class App : Application
{
    private AppServices? _services;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        ApplicationThemeManager.Apply(ApplicationTheme.Dark);
        ApplicationAccentColorManager.Apply(Color.FromRgb(250, 250, 250), ApplicationTheme.Dark);

        var pl = new CultureInfo("pl-PL");
        CultureInfo.DefaultThreadCurrentCulture = pl;
        CultureInfo.DefaultThreadCurrentUICulture = pl;
        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(pl.IetfLanguageTag)));

        DispatcherUnhandledException += (_, args) =>
        {
            LogException(args.Exception);
            FlowConfirmDialog.ShowAlert("Flow – Błąd", $"Wystąpił nieoczekiwany błąd:\n{args.Exception.Message}");
            args.Handled = true;
        };

        try
        {
            DatabaseInitializer.Initialize();
        }
        catch (Exception ex)
        {
            LogException(ex);
            FlowConfirmDialog.ShowAlert("Flow – Błąd uruchomienia", $"Nie udało się zainicjować bazy danych:\n{ex.Message}");
            Shutdown(1);
            return;
        }

        _services = new AppServices();
        var vm = new MainViewModel(_services);
        var window = new MainWindow(vm);
        MainWindow = window;
        window.Show();

        await vm.InitializeAsync();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (_services != null)
        {
            try
            {
                var settings = _services.Data.GetSettingsAsync().GetAwaiter().GetResult();
                if (settings.AutomaticBackups)
                {
                    _services.Backup.CreateAutomaticBackupAsync(settings.AutomaticBackupsToKeep).GetAwaiter().GetResult();
                }
            }
            catch (Exception ex)
            {
                LogException(ex);
            }
        }
        base.OnExit(e);
    }

    private static void LogException(Exception ex)
    {
        try
        {
            AppPaths.EnsureDirectories();
            var file = Path.Combine(AppPaths.LogsDir, $"error_{DateTime.Now:yyyy-MM-dd}.log");
            File.AppendAllText(file, $"[{DateTime.Now:HH:mm:ss}] {ex}\n\n");
        }
        catch { }
    }
}
