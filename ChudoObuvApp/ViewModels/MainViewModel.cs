using System.Collections.ObjectModel;
using ChudoObuvApp.Models;
using ChudoObuvApp.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ChudoObuvApp.ViewModels
{
    public partial class MainViewModel : ObservableObject
    {
        private readonly DatabaseService _databaseService;
        private readonly UserSessionService _sessionService;
        private readonly IDialogService _dialogService;
        private readonly CatalogViewModel _catalogViewModel;

        private readonly ObservableCollection<CartOrderItem> _customerCart = new ObservableCollection<CartOrderItem>();
        private readonly ObservableCollection<CartOrderItem> _managerCart = new ObservableCollection<CartOrderItem>();

        [ObservableProperty]
        private ObservableObject? _currentViewModel;

        [ObservableProperty]
        private string _windowTitle = "Чудо Обувь – Каталог товаров";

        public UserSessionService Session
        {
            get
            {
                return _sessionService;
            }
        }

        public MainViewModel(
            DatabaseService databaseService,
            UserSessionService sessionService,
            IDialogService dialogService)
        {
            _databaseService = databaseService;
            _sessionService = sessionService;
            _dialogService = dialogService;

            _catalogViewModel = new CatalogViewModel(
                _databaseService,
                _sessionService,
                _dialogService,
                OpenProductDetails);

            CurrentViewModel = _catalogViewModel;
        }

        public async Task InitializeAsync()
        {
            try
            {
                await _databaseService.TestConnectionAsync();
                await _catalogViewModel.LoadDataAsync();
            }
            catch (Exception ex)
            {
                _dialogService.ShowError(
                    "Ошибка подключения к базе данных",
                    $"Не удалось подключиться к MS SQL Server LocalDB: {ex.Message}",
                    "Убедитесь, что экземпляр LocalDB запущен и выполнен скрипт Database/ChudoObuvDb.sql.");
            }
        }

        [RelayCommand]
        private void OpenLogin()
        {
            LoginViewModel loginViewModel = new LoginViewModel(
                _databaseService,
                _sessionService,
                _dialogService,
                onLoginSucceeded: () =>
                {
                    _customerCart.Clear();
                    _catalogViewModel.RefreshAccessState();
                    NavigateToCatalog();
                },
                onGoBack: NavigateToCatalog);

            WindowTitle = "Чудо Обувь – Авторизация";
            CurrentViewModel = loginViewModel;
        }

        [RelayCommand]
        private void SignOut()
        {
            if (_customerCart.Count > 0)
            {
                bool confirmSignOut = _dialogService.ShowConfirmation(
                    "Выход из учётной записи",
                    "В текущем заказе есть неподтверждённые позиции. Выйти из учётной записи?",
                    "Неоформленные позиции заказа будут очищены.");

                if (!confirmSignOut)
                {
                    return;
                }
            }

            _customerCart.Clear();
            _managerCart.Clear();
            _sessionService.SignOut();
            _catalogViewModel.RefreshAccessState();
            NavigateToCatalog();
        }

        [RelayCommand]
        private void OpenOrders()
        {
            if (!_sessionService.CanManageOrders)
            {
                _dialogService.ShowWarning(
                    "Недостаточно прав",
                    "Работа со списком заказов доступна только Менеджеру и Администратору.",
                    "Выполните вход под учётной записью сотрудника.");
                return;
            }

            OrdersViewModel ordersViewModel = new OrdersViewModel(
                _databaseService,
                _sessionService,
                _dialogService,
                onStartNewOrder: StartOrderPickerForCustomer,
                onCatalogDataChanged: async () => await _catalogViewModel.LoadDataAsync(),
                onGoBack: NavigateToCatalog);

            WindowTitle = "Чудо Обувь – Управление заказами";
            CurrentViewModel = ordersViewModel;
            _ = ordersViewModel.LoadDataAsync();
        }

        private void NavigateToCatalog()
        {
            WindowTitle = "Чудо Обувь – Каталог товаров";
            CurrentViewModel = _catalogViewModel;
        }

        private void OpenProductDetails(ProductCatalogItem product, UserAccount? targetCustomer, DateTime? targetDate)
        {
            bool isManagerMode = targetCustomer != null;
            ObservableCollection<CartOrderItem> activeCart = isManagerMode ? _managerCart : _customerCart;
            ObservableObject previousViewModel = CurrentViewModel ?? _catalogViewModel;
            string previousTitle = WindowTitle;

            ProductOrderViewModel productViewModel = new ProductOrderViewModel(
                _databaseService,
                _sessionService,
                _dialogService,
                product.ProductId,
                activeCart,
                targetCustomer,
                targetDate,
                onOrderCompleted: async () =>
                {
                    await _catalogViewModel.LoadDataAsync();
                    if (isManagerMode)
                    {
                        OpenOrders();
                    }
                    else
                    {
                        NavigateToCatalog();
                    }
                },
                onGoBack: () =>
                {
                    WindowTitle = previousTitle;
                    CurrentViewModel = previousViewModel;
                },
                onNavigateToLogin: OpenLogin);

            WindowTitle = "Чудо Обувь – Просмотр товара и оформление заказа";
            CurrentViewModel = productViewModel;
            _ = productViewModel.LoadDataAsync();
        }

        private void StartOrderPickerForCustomer(UserAccount customer, DateTime orderDate)
        {
            _managerCart.Clear();

            CatalogViewModel pickerCatalogViewModel = new CatalogViewModel(
                _databaseService,
                _sessionService,
                _dialogService,
                OpenProductDetails,
                isOrderPickerMode: true,
                targetOrderCustomer: customer,
                targetOrderDate: orderDate,
                onCancelPicker: () =>
                {
                    _managerCart.Clear();
                    OpenOrders();
                });

            WindowTitle = "Чудо Обувь – Выбор товара для заказа";
            CurrentViewModel = pickerCatalogViewModel;
            _ = pickerCatalogViewModel.LoadDataAsync();
        }
    }
}
