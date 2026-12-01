using ChudoObuvApp.Models;
using ChudoObuvApp.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ChudoObuvApp.ViewModels
{
    public partial class LoginViewModel : ObservableObject
    {
        private readonly DatabaseService _databaseService;
        private readonly UserSessionService _sessionService;
        private readonly IDialogService _dialogService;
        private readonly Action _onLoginSucceeded;
        private readonly Action _onGoBack;

        [ObservableProperty]
        private string _loginText = string.Empty;

        [ObservableProperty]
        private bool _isBusy;

        public LoginViewModel(
            DatabaseService databaseService,
            UserSessionService sessionService,
            IDialogService dialogService,
            Action onLoginSucceeded,
            Action onGoBack)
        {
            _databaseService = databaseService;
            _sessionService = sessionService;
            _dialogService = dialogService;
            _onLoginSucceeded = onLoginSucceeded;
            _onGoBack = onGoBack;
        }

        [RelayCommand]
        private async Task SignInAsync()
        {
            if (IsBusy)
            {
                return;
            }

            string trimmedLogin = LoginText.Trim();
            if (string.IsNullOrWhiteSpace(trimmedLogin))
            {
                _dialogService.ShowWarning(
                    "Не указан логин",
                    "Пожалуйста, введите логин пользователя для входа в систему.",
                    "Вход в систему выполняется только по логину без пароля (например: isivanov, papetrov, asidorova).");
                return;
            }

            IsBusy = true;
            try
            {
                UserAccount? user = await _databaseService.GetUserByLoginAsync(trimmedLogin);
                if (user == null)
                {
                    _dialogService.ShowError(
                        "Пользователь не найден",
                        $"Пользователь с логином «{trimmedLogin}» не найден в базе данных.",
                        "Проверьте правильность ввода логина или вернитесь в каталог в режиме гостя.");
                    return;
                }

                _sessionService.SignIn(user);
                _onLoginSucceeded();
            }
            catch (Exception ex)
            {
                _dialogService.ShowError(
                    "Ошибка авторизации",
                    $"Не удалось выполнить проверку логина: {ex.Message}",
                    "Проверьте подключение к MS SQL Server LocalDB и повторите попытку.");
            }
            finally
            {
                IsBusy = false;
            }
        }

        [RelayCommand]
        private void GoBack()
        {
            _onGoBack();
        }
    }
}
