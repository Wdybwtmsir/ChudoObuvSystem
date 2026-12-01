using System.Collections.ObjectModel;
using ChudoObuvApp.Models;
using ChudoObuvApp.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ChudoObuvApp.ViewModels
{
    public enum PriceSortOption
    {
        Default = 0,
        PriceAscending = 1,
        PriceDescending = 2
    }

    public class SortOptionItem
    {
        public PriceSortOption Option { get; set; }

        public string DisplayName { get; set; } = string.Empty;

        public override string ToString()
        {
            return DisplayName;
        }
    }

    public partial class CatalogViewModel : ObservableObject
    {
        private readonly DatabaseService _databaseService;
        private readonly UserSessionService _sessionService;
        private readonly IDialogService _dialogService;
        private readonly Action<ProductCatalogItem, UserAccount?, DateTime?> _onOpenProduct;
        private readonly Action? _onCancelPicker;

        private List<ProductCatalogItem> _allProducts = new List<ProductCatalogItem>();
        private bool _isInitializingFilters;

        [ObservableProperty]
        private ObservableCollection<ProductCatalogItem> _filteredProducts = new ObservableCollection<ProductCatalogItem>();

        [ObservableProperty]
        private ObservableCollection<CategoryItem> _categories = new ObservableCollection<CategoryItem>();

        [ObservableProperty]
        private CategoryItem? _selectedCategory;

        [ObservableProperty]
        private string _searchText = string.Empty;

        [ObservableProperty]
        private SortOptionItem? _selectedSortOption;

        [ObservableProperty]
        private bool _isLoading;

        [ObservableProperty]
        private int _totalModelsCount;

        [ObservableProperty]
        private int _visibleModelsCount;

        [ObservableProperty]
        private bool _isOrderPickerMode;

        [ObservableProperty]
        private UserAccount? _targetOrderCustomer;

        [ObservableProperty]
        private DateTime _targetOrderDate = DateTime.Today;

        public UserSessionService Session
        {
            get
            {
                return _sessionService;
            }
        }

        public List<SortOptionItem> SortOptions { get; } = new List<SortOptionItem>
        {
            new SortOptionItem
            {
                Option = PriceSortOption.Default,
                DisplayName = "Без сортировки"
            },
            new SortOptionItem
            {
                Option = PriceSortOption.PriceAscending,
                DisplayName = "Цена: по возрастанию"
            },
            new SortOptionItem
            {
                Option = PriceSortOption.PriceDescending,
                DisplayName = "Цена: по убыванию"
            }
        };

        public bool ShowFilterBar
        {
            get
            {
                return _sessionService.CanFilterAndOrder || IsOrderPickerMode;
            }
        }

        public string PickerBannerText
        {
            get
            {
                if (IsOrderPickerMode && TargetOrderCustomer != null)
                {
                    return $"Оформление заказа для клиента: {TargetOrderCustomer.FullName} (дата: {TargetOrderDate:dd.MM.yyyy}). Нажмите на карточку обуви для выбора размера.";
                }

                return string.Empty;
            }
        }

        public CatalogViewModel(
            DatabaseService databaseService,
            UserSessionService sessionService,
            IDialogService dialogService,
            Action<ProductCatalogItem, UserAccount?, DateTime?> onOpenProduct,
            bool isOrderPickerMode = false,
            UserAccount? targetOrderCustomer = null,
            DateTime? targetOrderDate = null,
            Action? onCancelPicker = null)
        {
            _databaseService = databaseService;
            _sessionService = sessionService;
            _dialogService = dialogService;
            _onOpenProduct = onOpenProduct;
            _isOrderPickerMode = isOrderPickerMode;
            _targetOrderCustomer = targetOrderCustomer;
            _targetOrderDate = targetOrderDate ?? DateTime.Today;
            _onCancelPicker = onCancelPicker;

            _selectedSortOption = SortOptions[0];
        }

        public void RefreshAccessState()
        {
            OnPropertyChanged(nameof(ShowFilterBar));

            if (!_sessionService.CanFilterAndOrder && !IsOrderPickerMode)
            {
                _isInitializingFilters = true;
                SearchText = string.Empty;
                if (Categories.Count > 0)
                {
                    SelectedCategory = Categories[0];
                }
                SelectedSortOption = SortOptions[0];
                _isInitializingFilters = false;
                ApplyFiltersAndSort();
            }
        }

        public async Task LoadDataAsync()
        {
            if (IsLoading)
            {
                return;
            }

            IsLoading = true;
            try
            {
                int previousCategoryId = SelectedCategory?.CategoryId ?? 0;

                List<CategoryItem> loadedCategories = await _databaseService.GetCategoriesAsync();
                List<ProductCatalogItem> loadedProducts = await _databaseService.GetCatalogProductsAsync(DateTime.Today);

                _isInitializingFilters = true;
                Categories.Clear();
                Categories.Add(new CategoryItem
                {
                    CategoryId = 0,
                    CategoryName = "Все категории"
                });

                foreach (CategoryItem category in loadedCategories)
                {
                    Categories.Add(category);
                }

                CategoryItem? restoredCategory = Categories.FirstOrDefault(c => c.CategoryId == previousCategoryId);
                SelectedCategory = restoredCategory ?? Categories.FirstOrDefault();

                if (SelectedSortOption == null)
                {
                    SelectedSortOption = SortOptions[0];
                }

                _isInitializingFilters = false;

                _allProducts = loadedProducts;
                TotalModelsCount = _allProducts.Count;
                ApplyFiltersAndSort();
            }
            catch (Exception ex)
            {
                _dialogService.ShowError(
                    "Ошибка загрузки каталога",
                    $"Не удалось получить данные каталога из базы данных: {ex.Message}",
                    "Убедитесь, что база данных ChudoObuvDb создана и доступна.");
            }
            finally
            {
                _isInitializingFilters = false;
                IsLoading = false;
            }
        }

        partial void OnSearchTextChanged(string value)
        {
            if (!_isInitializingFilters)
            {
                ApplyFiltersAndSort();
            }
        }

        partial void OnSelectedCategoryChanged(CategoryItem? value)
        {
            if (!_isInitializingFilters)
            {
                ApplyFiltersAndSort();
            }
        }

        partial void OnSelectedSortOptionChanged(SortOptionItem? value)
        {
            if (!_isInitializingFilters)
            {
                ApplyFiltersAndSort();
            }
        }

        private void ApplyFiltersAndSort()
        {
            IEnumerable<ProductCatalogItem> query = _allProducts;

            if (ShowFilterBar)
            {
                if (SelectedCategory != null && SelectedCategory.CategoryId > 0)
                {
                    int categoryId = SelectedCategory.CategoryId;
                    query = query.Where(product => product.CategoryId == categoryId);
                }

                string trimmedSearch = SearchText.Trim();
                if (!string.IsNullOrWhiteSpace(trimmedSearch))
                {
                    query = query.Where(product =>
                        product.ProductName.Contains(trimmedSearch, StringComparison.OrdinalIgnoreCase)
                        || product.Description.Contains(trimmedSearch, StringComparison.OrdinalIgnoreCase));
                }

                // Сохраняем выбранный пользователем порядок сортировки при любом изменении поиска или фильтра
                PriceSortOption sortOption = SelectedSortOption?.Option ?? PriceSortOption.Default;
                if (sortOption == PriceSortOption.PriceAscending)
                {
                    query = query.OrderBy(product => product.DiscountedPrice).ThenBy(product => product.ProductId);
                }
                else if (sortOption == PriceSortOption.PriceDescending)
                {
                    query = query.OrderByDescending(product => product.DiscountedPrice).ThenBy(product => product.ProductId);
                }
            }

            List<ProductCatalogItem> resultList = query.ToList();
            FilteredProducts = new ObservableCollection<ProductCatalogItem>(resultList);
            VisibleModelsCount = resultList.Count;
        }

        [RelayCommand]
        private void SelectProduct(ProductCatalogItem? product)
        {
            if (product == null)
            {
                return;
            }

            DateTime? orderDate = IsOrderPickerMode ? TargetOrderDate : null;
            UserAccount? customer = IsOrderPickerMode ? TargetOrderCustomer : null;
            _onOpenProduct(product, customer, orderDate);
        }

        [RelayCommand]
        private void CancelPicker()
        {
            _onCancelPicker?.Invoke();
        }
    }
}
