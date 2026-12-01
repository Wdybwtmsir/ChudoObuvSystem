using System.Windows;
using ChudoObuvApp.Services;
using ChudoObuvApp.ViewModels;
using ChudoObuvApp.Views;

namespace ChudoObuvApp
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            DispatcherUnhandledException += (sender, args) =>
            {
                DialogService fallbackDialog = new DialogService();
                fallbackDialog.ShowError(
                    "Непредвиденная ошибка",
                    $"Произошла ошибка в работе приложения: {args.Exception.Message}",
                    "Приложение продолжит работу. Повторите действие или проверьте подключение к базе данных.");
                args.Handled = true;
            };

            SettingsService settingsService = new SettingsService();
            DatabaseService databaseService = new DatabaseService(settingsService);
            UserSessionService sessionService = new UserSessionService();
            IDialogService dialogService = new DialogService();

            MainViewModel mainViewModel = new MainViewModel(
                databaseService,
                sessionService,
                dialogService);

            MainWindow mainWindow = new MainWindow
            {
                DataContext = mainViewModel
            };

            MainWindow = mainWindow;
            mainWindow.Show();

            _ = mainViewModel.InitializeAsync();
        }
    }
}
