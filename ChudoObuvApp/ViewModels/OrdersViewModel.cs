using System.Collections.ObjectModel;
using ChudoObuvApp.Models;
using ChudoObuvApp.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ChudoObuvApp.ViewModels
{
    public partial class OrdersViewModel : ObservableObject
    {
        private readonly DatabaseService _databaseService;
        private readonly UserSessionService _sessionService;
        private readonly IDialogService _dialogService;
        private readonly Action<UserAccount, DateTime> _onStartNewOrder;
        private readonly Func<Task> _onCatalogDataChanged;
        private readonly Action _onGoBack;

        private bool _suppressSelectionLoad;

        [ObservableProperty]
        private ObservableCollection<OrderSummary> _orders = new ObservableCollection<OrderSummary>();

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasSelectedOrder))]
        private OrderSummary? _selectedOrder;

        [ObservableProperty]
        private ObservableCollection<OrderDetailItem> _selectedOrderItems = new ObservableCollection<OrderDetailItem>();

        [ObservableProperty]
        private ObservableCollection<UserAccount> _customers = new ObservableCollection<UserAccount>();

        [ObservableProperty]
        private UserAccount? _selectedNewOrderCustomer;

        [ObservableProperty]
        private DateTime _newOrderDate = DateTime.Today;

        [ObservableProperty]
        private DateTime _editableOrderDate = DateTime.Today;

        [ObservableProperty]
        private bool _isLoading;

        public UserSessionService Session
        {
            get
            {
                return _sessionService;
            }
        }

        public bool HasSelectedOrder
        {
            get
            {
                return SelectedOrder != null;
            }
        }

        public bool CanEditOrderDetails
        {
            get
            {
                return _sessionService.CanEditOrders;
            }
        }

        public string SelectedOrderTotalFormatted
        {
            get
            {
                decimal total = SelectedOrderItems.Sum(item => item.LineTotal);
                return $"{total:N2} ₽";
            }
        }

        public OrdersViewModel(
            DatabaseService databaseService,
            UserSessionService sessionService,
            IDialogService dialogService,
            Action<UserAccount, DateTime> onStartNewOrder,
            Func<Task> onCatalogDataChanged,
            Action onGoBack)
        {
            _databaseService = databaseService;
            _sessionService = sessionService;
            _dialogService = dialogService;
            _onStartNewOrder = onStartNewOrder;
            _onCatalogDataChanged = onCatalogDataChanged;
            _onGoBack = onGoBack;
        }

        public async Task LoadDataAsync(int? selectOrderId = null)
        {
            IsLoading = true;
            try
            {
                int? targetOrderId = selectOrderId ?? SelectedOrder?.OrderId;

                List<OrderSummary> loadedOrders = await _databaseService.GetOrdersAsync();
                Orders = new ObservableCollection<OrderSummary>(loadedOrders);

                if (Customers.Count == 0)
                {
                    List<UserAccount> loadedUsers = await _databaseService.GetAllUsersAsync();
                    Customers = new ObservableCollection<UserAccount>(loadedUsers);

                    UserAccount? defaultCustomer = Customers.FirstOrDefault(
                        user => user.RoleType == UserRoleType.AuthorizedClient)
                        ?? Customers.FirstOrDefault();

                    SelectedNewOrderCustomer = defaultCustomer;
                }

                OrderSummary? orderToSelect = targetOrderId.HasValue
                    ? Orders.FirstOrDefault(order => order.OrderId == targetOrderId.Value)
                    : Orders.FirstOrDefault();

                _suppressSelectionLoad = true;
                SelectedOrder = orderToSelect ?? Orders.FirstOrDefault();
                _suppressSelectionLoad = false;

                if (SelectedOrder != null)
                {
                    EditableOrderDate = SelectedOrder.OrderDate;
                    await LoadSelectedOrderItemsAsync(SelectedOrder.OrderId);
                }
                else
                {
                    SelectedOrderItems.Clear();
                    OnPropertyChanged(nameof(SelectedOrderTotalFormatted));
                }
            }
            catch (Exception ex)
            {
                _dialogService.ShowError(
                    "Ошибка загрузки заказов",
                    $"Не удалось загрузить список заказов: {ex.Message}",
                    "Проверьте подключение к MS SQL Server LocalDB и повторите попытку.");
            }
            finally
            {
                _suppressSelectionLoad = false;
                IsLoading = false;
            }
        }

        partial void OnSelectedOrderChanged(OrderSummary? value)
        {
            if (_suppressSelectionLoad)
            {
                return;
            }

            if (value == null)
            {
                SelectedOrderItems.Clear();
                OnPropertyChanged(nameof(SelectedOrderTotalFormatted));
                return;
            }

            EditableOrderDate = value.OrderDate;
            _ = LoadSelectedOrderItemsAsync(value.OrderId);
        }

        private async Task LoadSelectedOrderItemsAsync(int orderId)
        {
            try
            {
                List<OrderDetailItem> items = await _databaseService.GetOrderItemsAsync(orderId);
                SelectedOrderItems = new ObservableCollection<OrderDetailItem>(items);
                OnPropertyChanged(nameof(SelectedOrderTotalFormatted));
            }
            catch (Exception ex)
            {
                _dialogService.ShowError(
                    "Ошибка загрузки состава заказа",
                    $"Не удалось загрузить позиции выбранного заказа: {ex.Message}",
                    "Попробуйте выбрать заказ повторно.");
            }
        }

        [RelayCommand]
        private void StartNewOrder()
        {
            if (SelectedNewOrderCustomer == null)
            {
                _dialogService.ShowWarning(
                    "Не выбран клиент",
                    "Выберите клиента из списка перед созданием нового заказа.",
                    "Клиент выбирается в выпадающем списке панели создания заказа.");
                return;
            }

            _onStartNewOrder(SelectedNewOrderCustomer, NewOrderDate);
        }

        [RelayCommand]
        private async Task DeleteSelectedOrderAsync()
        {
            if (SelectedOrder == null)
            {
                _dialogService.ShowWarning(
                    "Заказ не выбран",
                    "Выберите заказ в таблице для его удаления.",
                    "Кликните по нужной строке в списке заказов.");
                return;
            }

            bool confirmed = _dialogService.ShowConfirmation(
                "Удаление заказа",
                $"Вы действительно хотите безвозвратно удалить заказ № {SelectedOrder.OrderNumber} клиента {SelectedOrder.CustomerFullName}?",
                "Все товарные позиции заказа будут возвращены на склад.");

            if (!confirmed)
            {
                return;
            }

            IsLoading = true;
            try
            {
                await _databaseService.DeleteOrderAsync(SelectedOrder.OrderId);
                await LoadDataAsync();
                await _onCatalogDataChanged();

                _dialogService.ShowInfo(
                    "Заказ удалён",
                    "Заказ успешно удалён, остатки товаров на складе восстановлены.");
            }
            catch (Exception ex)
            {
                _dialogService.ShowError(
                    "Ошибка удаления заказа",
                    $"Не удалось удалить заказ: {ex.Message}",
                    "Проверьте подключение к базе данных.");
            }
            finally
            {
                IsLoading = false;
            }
        }

        [RelayCommand]
        private async Task SaveOrderDateAsync()
        {
            if (!CanEditOrderDetails)
            {
                _dialogService.ShowError(
                    "Доступ запрещён",
                    "Редактирование даты заказа доступно только Администратору.",
                    "Обратитесь к администратору системы.");
                return;
            }

            if (SelectedOrder == null)
            {
                _dialogService.ShowWarning(
                    "Заказ не выбран",
                    "Выберите заказ в списке для изменения даты.");
                return;
            }

            IsLoading = true;
            try
            {
                int currentOrderId = SelectedOrder.OrderId;
                await _databaseService.UpdateOrderDateAsync(currentOrderId, EditableOrderDate);
                await LoadDataAsync(currentOrderId);
                await _onCatalogDataChanged();

                _dialogService.ShowInfo(
                    "Дата заказа обновлена",
                    $"Дата заказа № {SelectedOrder?.OrderNumber} изменена на {EditableOrderDate:dd.MM.yyyy}.");
            }
            catch (Exception ex)
            {
                _dialogService.ShowError(
                    "Ошибка изменения даты",
                    $"Не удалось сохранить новую дату заказа: {ex.Message}",
                    "Проверьте корректность даты и подключение к базе данных.");
            }
            finally
            {
                IsLoading = false;
            }
        }

        [RelayCommand]
        private async Task DeleteOrderItemAsync(OrderDetailItem? item)
        {
            if (!CanEditOrderDetails)
            {
                _dialogService.ShowError(
                    "Доступ запрещён",
                    "Удаление товарных позиций из заказа доступно только Администратору.",
                    "Менеджер может просматривать состав заказа, создавать и удалять заказы целиком.");
                return;
            }

            if (item == null || SelectedOrder == null)
            {
                return;
            }

            bool confirmed = _dialogService.ShowConfirmation(
                "Удаление позиции заказа",
                $"Удалить «{item.ModelTitle}» (размер {item.SizeDisplay}, {item.Quantity} пар) из заказа № {SelectedOrder.OrderNumber}?",
                "Операция необратима. Товар будет возвращён в остатки на складе.");

            if (!confirmed)
            {
                return;
            }

            IsLoading = true;
            try
            {
                int currentOrderId = SelectedOrder.OrderId;
                await _databaseService.DeleteOrderItemAsync(item.OrderItemId);
                await LoadDataAsync(currentOrderId);
                await _onCatalogDataChanged();

                _dialogService.ShowInfo(
                    "Позиция удалена",
                    "Товарная позиция удалена из заказа, итоговая сумма и остатки пересчитаны.");
            }
            catch (Exception ex)
            {
                _dialogService.ShowError(
                    "Ошибка удаления позиции",
                    $"Не удалось удалить позицию из заказа: {ex.Message}",
                    "Попробуйте обновить список заказов.");
            }
            finally
            {
                IsLoading = false;
            }
        }

        [RelayCommand]
        private void GoBack()
        {
            _onGoBack();
        }
    }
}
