namespace ChudoObuvApp.Models
{
    public class SizeStockItem
    {
        public int StockItemId { get; set; }

        public int SizeId { get; set; }

        public decimal SizeValue { get; set; }

        public int AvailableQuantity { get; set; }

        public bool IsAvailable
        {
            get
            {
                return AvailableQuantity > 0;
            }
        }

        public string SizeText
        {
            get
            {
                return SizeValue.ToString("0.#");
            }
        }

        public string DisplayText
        {
            get
            {
                if (IsAvailable)
                {
                    return $"{SizeText} — в наличии: {AvailableQuantity} пар";
                }

                return $"{SizeText} — нет в наличии";
            }
        }

        public override string ToString()
        {
            return DisplayText;
        }
    }
}
