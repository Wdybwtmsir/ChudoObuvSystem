namespace ChudoObuvApp.Models
{
    public class OrderSummary
    {
        public int OrderId { get; set; }

        public int OrderNumber { get; set; }

        public DateTime OrderDate { get; set; }

        public int UserId { get; set; }

        public string CustomerFullName { get; set; } = string.Empty;

        public decimal TotalAmount { get; set; }

        public string OrderDateFormatted
        {
            get
            {
                return OrderDate.ToString("dd.MM.yyyy");
            }
        }

        public string TotalAmountFormatted
        {
            get
            {
                return $"{TotalAmount:N2} ₽";
            }
        }
    }
}
