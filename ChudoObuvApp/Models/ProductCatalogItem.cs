namespace ChudoObuvApp.Models
{
    public class ProductCatalogItem
    {
        public int ProductId { get; set; }

        public int CategoryId { get; set; }

        public string CategoryName { get; set; } = string.Empty;

        public int SubcategoryId { get; set; }

        public string SubcategoryName { get; set; } = string.Empty;

        public int ManufacturerId { get; set; }

        public string ManufacturerName { get; set; } = string.Empty;

        public string ProductName { get; set; } = string.Empty;

        public string ImageFileName { get; set; } = string.Empty;

        public string ImageFullPath { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public string Composition { get; set; } = string.Empty;

        public decimal BasePrice { get; set; }

        public int DiscountPercent { get; set; }

        public decimal DiscountedPrice { get; set; }

        public int TotalStockQuantity { get; set; }

        public string StockStatusText { get; set; } = string.Empty;

        public bool IsCriticalStock { get; set; }

        public bool HasDiscount
        {
            get
            {
                return DiscountPercent > 0;
            }
        }

        public string TitleHeader
        {
            get
            {
                return $"{ManufacturerName} | {ProductName}";
            }
        }

        public string CategoryDisplay
        {
            get
            {
                if (string.IsNullOrWhiteSpace(SubcategoryName))
                {
                    return $"Категория: {CategoryName}";
                }

                return $"Категория: {CategoryName} ({SubcategoryName})";
            }
        }

        public string StockDisplay
        {
            get
            {
                return $"Количество: {StockStatusText}";
            }
        }

        public string CompositionDisplay
        {
            get
            {
                return $"Состав: {Composition}";
            }
        }

        public string BasePriceFormatted
        {
            get
            {
                return $"{BasePrice:N2} ₽";
            }
        }

        public string DiscountedPriceFormatted
        {
            get
            {
                return $"{DiscountedPrice:N2} ₽";
            }
        }

        public string DiscountBadgeText
        {
            get
            {
                return $"Скидка {DiscountPercent}%";
            }
        }
    }
}
