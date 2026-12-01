using System.Collections.ObjectModel;
using ChudoObuvApp.Models;
using ChudoObuvApp.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ChudoObuvApp.ViewModels
{
    public partial class ProductOrderViewModel : ObservableObject
    {
        private readonly DatabaseService _databaseService;
        private readonly UserSessionService _sessionService;
        private readonly IDialogService _dialogService;
        private readonly int _productId;
        private readonly UserAccount? _targetOrderCustomer;
        private readonly DateTime _orderDate;
        private readonly bool _isManagerOrderMode;
        private readonly Func<Task> _onOrderCompleted;
        private readonly Action _onGoBack;
        private readonly Action _onNavigateToLogin;

        [ObservableProperty]
        private ProductCatalogItem? _product;

        [ObservableProperty]
        private ObservableCollection<SizeStockItem> _allSizes = new ObservableCollection<SizeStockItem>();

        [ObservableProperty]
        private ObservableCollection<SizeStockItem> _availableSizes = new ObservableCollection<SizeStockItem>();

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(MaxSelectableQuantity))]
        [NotifyPropertyChangedFor(nameof(AvailableForSelectedSizeText))]
        private SizeStockItem? _selectedSize;

        [ObservableProperty]
        private string _quantityText = "1";

        [ObservableProperty]
        private bool _isLoading;

        public ObservableCollection<CartOrderItem> CartItems { get; }

        public UserSessionService Session
        {
            get
            {
                return _sessionService;
            }
        }

        public bool CanPlaceOrder
        {
            get
            {
                return _sessionService.IsAuthenticated || _isManagerOrderMode;
            }
        }

        public bool HasAvailableSizes
        {
            get
            {
                return AvailableSizes.Count > 0;
            }
        }

        public bool HasCartItems
        {
            get
            {
                return CartItems.Count > 0;
            }
        }

        public string OrderRecipientInfo
        {
            get
            {
                if (_isManagerOrderMode && _targetOrderCustomer != null)
                {
                    return $"Клиент: {_targetOrderCustomer.FullName} | Дата заказа: {_orderDate:dd.MM.yyyy}";
                }

                if (_sessionService.CurrentUser != null)
                {
                    return $"Покупатель: {_sessionService.CurrentUser.FullName} | Дата заказа: {_orderDate:dd.MM.yyyy}";
                }

                return "Для оформления заказа необходимо войти в систему по логину.";
            }
        }

        public int MaxSelectableQuantity
        {
            get
            {
                if (SelectedSize == null)
                {
                    return 0;
                }

                int alreadyInCart = CartItems
                    .Where(item => item.StockItemId == SelectedSize.StockItemId)
                    .Sum(item => item.Quantity);

                int remaining = SelectedSize.AvailableQuantity - alreadyInCart;
                if (remaining < 0)
                {
                    return 0;
                }

                return remaining;
            }
        }

        public string AvailableForSelectedSizeText
        {
            get
            {
                if (SelectedSize == null)
                {
                    return "Выберите доступный размер";
                }

                return $"Доступно для добавления: {MaxSelectableQuantity} пар (всего на складе: {SelectedSize.AvailableQuantity})";
            }
        }

        public string CartTotalFormatted
        {
            get
            {
                decimal total = CartItems.Sum(item => item.LineTotal);
                return $"{total:N2} ₽";
            }
        }

        public ProductOrderViewModel(
            DatabaseService databaseService,
            UserSessionService sessionService,
            IDialogService dialogService,
            int productId,
            ObservableCollection<CartOrderItem> sharedCartItems,
            UserAccount? targetOrderCustomer,
            DateTime? targetOrderDate,
            Func<Task> onOrderCompleted,
            Action onGoBack,
            Action onNavigateToLogin)
        {
            _databaseService = databaseService;
            _sessionService = sessionService;
            _dialogService = dialogService;
            _productId = productId;
            CartItems = sharedCartItems;
            _targetOrderCustomer = targetOrderCustomer;
            _orderDate = targetOrderDate ?? DateTime.Today;
            _isManagerOrderMode = targetOrderCustomer != null;
            _onOrderCompleted = onOrderCompleted;
            _onGoBack = onGoBack;
            _onNavigateToLogin = onNavigateToLogin;

            CartItems.CollectionChanged += OnCartItemsCollectionChanged;
        }

        private void OnCartItemsCollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            OnPropertyChanged(nameof(HasCartItems));
            OnPropertyChanged(nameof(CartTotalFormatted));
            OnPropertyChanged(nameof(MaxSelectableQuantity));
            OnPropertyChanged(nameof(AvailableForSelectedSizeText));
        }

        public async Task LoadDataAsync()
        {
            IsLoading = true;
            try
            {
                ProductCatalogItem? freshProduct = await _databaseService.GetProductByIdAsync(_productId, DateTime.Today);
                if (freshProduct == null)
                {
                    _dialogService.ShowError(
                        "Товар не найден",
                        "Выбранная модель обуви отсутствует в базе данных.",
                        "Вернитесь в каталог для обновления списка.");
                    _onGoBack();
                    return;
                }

                List<SizeStockItem> loadedSizes = await _databaseService.GetProductSizesAsync(_productId);

                Product = freshProduct;
                AllSizes = new ObservableCollection<SizeStockItem>(loadedSizes);

                List<SizeStockItem> onlyAvailable = loadedSizes
                    .Where(size => size.IsAvailable)
                    .ToList();

                AvailableSizes = new ObservableCollection<SizeStockItem>(onlyAvailable);
                OnPropertyChanged(nameof(HasAvailableSizes));

                SelectedSize = AvailableSizes.FirstOrDefault();
                QuantityText = MaxSelectableQuantity > 0 ? "1" : "0";
            }
            catch (Exception ex)
            {
                _dialogService.ShowError(
                    "Ошибка загрузки карточки товара",
                    $"Не удалось загрузить актуальные данные модели: {ex.Message}",
                    "Проверьте подключение к базе данных и повторите попытку.");
            }
            finally
            {
                IsLoading = false;
            }
        }

        [RelayCommand]
        private void IncreaseQuantity()
        {
            if (SelectedSize == null)
            {
                return;
            }

            if (!int.TryParse(QuantityText, out int current))
            {
                current = 0;
            }

            if (current >= MaxSelectableQuantity)
            {
                _dialogService.ShowWarning(
                    "Превышен остаток",
                    $"Нельзя выбрать больше {MaxSelectableQuantity} пар выбранного размера.",
                    "Уменьшите количество или выберите другой размер.");
                return;
            }

            int nextValue = current + 1;
            QuantityText = nextValue.ToString();
        }

        [RelayCommand]
        private void DecreaseQuantity()
        {
            if (!int.TryParse(QuantityText, out int current))
            {
                QuantityText = "1";
                return;
            }

            if (current > 1)
            {
                int nextValue = current - 1;
                QuantityText = nextValue.ToString();
            }
        }

        [RelayCommand]
        private void AddToOrder()
        {
            if (!CanPlaceOrder)
            {
                bool goToLogin = _dialogService.ShowConfirmation(
                    "Требуется авторизация",
                    "Оформление заказа доступно только авторизованным пользователям.",
                    "Перейти на страницу авторизации?");
                if (goToLogin)
                {
                    _onNavigateToLogin();
                }

                return;
            }

            if (Product == null)
            {
                return;
            }

            if (SelectedSize == null || !SelectedSize.IsAvailable)
            {
                _dialogService.ShowWarning(
                    "Не выбран доступный размер",
                    "Выберите доступный для заказа размер обуви.",
                    "Размеры с нулевым остатком недоступны для заказа.");
                return;
            }

            if (!int.TryParse(QuantityText.Trim(), out int requestedQuantity) || requestedQuantity <= 0)
            {
                _dialogService.ShowError(
                    "Некорректное количество",
                    "Введите целое положительное число пар для заказа.",
                    "Допустимо указывать число от 1 до доступного остатка на складе.");
                QuantityText = MaxSelectableQuantity > 0 ? "1" : "0";
                return;
            }

            if (requestedQuantity > MaxSelectableQuantity)
            {
                _dialogService.ShowWarning(
                    "Недостаточно товара на складе",
                    $"Вы запросили {requestedQuantity} пар, но для размера {SelectedSize.SizeText} доступно только {MaxSelectableQuantity} пар.",
                    "Укажите количество не больше доступного остатка.");
                return;
            }

            CartOrderItem? existingItem = CartItems.FirstOrDefault(
                item => item.StockItemId == SelectedSize.StockItemId);

            if (existingItem != null)
            {
                int updatedQty = existingItem.Quantity + requestedQuantity;
                int itemIndex = CartItems.IndexOf(existingItem);
                CartItems[itemIndex] = new CartOrderItem
                {
                    StockItemId = existingItem.StockItemId,
                    ProductId = existingItem.ProductId,
                    ProductName = existingItem.ProductName,
                    ManufacturerName = existingItem.ManufacturerName,
                    SizeValue = existingItem.SizeValue,
                    Quantity = updatedQty,
                    UnitPrice = existingItem.UnitPrice,
                    MaxAvailableQuantity = existingItem.MaxAvailableQuantity
                };
            }
            else
            {
                CartOrderItem newItem = new CartOrderItem
                {
                    StockItemId = SelectedSize.StockItemId,
                    ProductId = Product.ProductId,
                    ProductName = Product.ProductName,
                    ManufacturerName = Product.ManufacturerName,
                    SizeValue = SelectedSize.SizeValue,
                    Quantity = requestedQuantity,
                    UnitPrice = Product.DiscountedPrice,
                    MaxAvailableQuantity = SelectedSize.AvailableQuantity
                };
                CartItems.Add(newItem);
            }

            OnPropertyChanged(nameof(MaxSelectableQuantity));
            OnPropertyChanged(nameof(AvailableForSelectedSizeText));
            OnPropertyChanged(nameof(CartTotalFormatted));

            QuantityText = MaxSelectableQuantity > 0 ? "1" : "0";

            _dialogService.ShowInfo(
                "Позиция добавлена",
                $"Модель «{Product.ProductName}» (размер {SelectedSize.SizeText}) добавлена в текущий заказ.",
                "Вы можете подтвердить заказ сейчас или вернуться в каталог и добавить другие модели.");
        }

        [RelayCommand]
        private void RemoveCartItem(CartOrderItem? item)
        {
            if (item == null)
            {
                return;
            }

            CartItems.Remove(item);
            OnPropertyChanged(nameof(MaxSelectableQuantity));
            OnPropertyChanged(nameof(AvailableForSelectedSizeText));
            OnPropertyChanged(nameof(CartTotalFormatted));

            if (MaxSelectableQuantity > 0 && (QuantityText == "0" || string.IsNullOrWhiteSpace(QuantityText)))
            {
                QuantityText = "1";
            }
        }

        [RelayCommand]
        private async Task ConfirmOrderAsync()
        {
            if (!CanPlaceOrder)
            {
                _dialogService.ShowWarning(
                    "Требуется авторизация",
                    "Войдите в систему по логину, чтобы подтвердить заказ.",
                    "Нажмите кнопку «Войти» в правом верхнем углу окна.");
                return;
            }

            if (CartItems.Count == 0)
            {
                _dialogService.ShowWarning(
                    "Заказ пуст",
                    "Добавьте хотя бы одну позицию обуви в заказ перед подтверждением.",
                    "Выберите размер, количество и нажмите «Добавить в заказ».");
                return;
            }

            UserAccount? recipient = _targetOrderCustomer ?? _sessionService.CurrentUser;
            if (recipient == null)
            {
                _dialogService.ShowError(
                    "Не определён клиент",
                    "Не удалось определить пользователя для оформления заказа.",
                    "Выполните вход в систему заново.");
                return;
            }

            bool confirmed = _dialogService.ShowConfirmation(
                "Подтверждение оформления заказа",
                $"Оформить заказ на {CartItems.Count} поз. на сумму {CartTotalFormatted}?",
                $"Клиент: {recipient.FullName}\nДата заказа: {_orderDate:dd.MM.yyyy}");

            if (!confirmed)
            {
                return;
            }

            IsLoading = true;
            try
            {
                (int _, int orderNumber) = await _databaseService.CreateOrderAsync(
                    recipient.UserId,
                    _orderDate,
                    CartItems.ToList());

                CartItems.Clear();

                _dialogService.ShowInfo(
                    "Заказ оформлен",
                    $"Заказ № {orderNumber} от {_orderDate:dd.MM.yyyy} успешно сохранён.",
                    "Остатки на складе и каталог товаров автоматически обновлены.");

                await _onOrderCompleted();
            }
            catch (Exception ex)
            {
                _dialogService.ShowError(
                    "Ошибка оформления заказа",
                    $"Не удалось сохранить заказ: {ex.Message}",
                    "Проверьте доступные остатки и подключение к базе данных.");
            }
            finally
            {
                IsLoading = false;
            }
        }

        [RelayCommand]
        private void CancelOrder()
        {
            if (CartItems.Count > 0)
            {
                bool confirmCancel = _dialogService.ShowConfirmation(
                    "Отказ от заказа",
                    "Отказаться от текущего заказа и очистить выбранные позиции?",
                    "Все добавленные в заказ позиции будут удалены без сохранения.");

                if (!confirmCancel)
                {
                    return;
                }

                CartItems.Clear();
            }

            _onGoBack();
        }

        [RelayCommand]
        private void GoBack()
        {
            _onGoBack();
        }
    }
}
