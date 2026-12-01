namespace ChudoObuvApp.Models
{
    public class CartOrderItem
    {
        public int StockItemId { get; set; }

        public int ProductId { get; set; }

        public string ProductName { get; set; } = string.Empty;

        public string ManufacturerName { get; set; } = string.Empty;

        public decimal SizeValue { get; set; }

        public int Quantity { get; set; }

        public decimal UnitPrice { get; set; }

        public int MaxAvailableQuantity { get; set; }

        public decimal LineTotal
        {
            get
            {
                return UnitPrice * Quantity;
            }
        }

        public string ModelTitle
        {
            get
            {
                return $"{ProductName} ({ManufacturerName})";
            }
        }

        public string SizeDisplay
        {
            get
            {
                return SizeValue.ToString("0.#");
            }
        }

        public string UnitPriceFormatted
        {
            get
            {
                return $"{UnitPrice:N2} ₽";
            }
        }

        public string LineTotalFormatted
        {
            get
            {
                return $"{LineTotal:N2} ₽";
            }
        }
    }
}
