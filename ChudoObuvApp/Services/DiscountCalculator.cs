namespace ChudoObuvApp.Services
{
    public static class DiscountCalculator
    {
        public const int NoRecentOrdersDiscountPercent = 25;

        public const int ManyStockThreshold = 5;

        public const int CriticalStockThreshold = 3;

        public static (DateTime StartDate, DateTime EndDate) GetPreviousCalendarMonthRange(DateTime calculationDate)
        {
            // Определяем строго календарные границы предыдущего месяца относительно даты расчета
            DateTime firstDayOfCurrentMonth = new DateTime(calculationDate.Year, calculationDate.Month, 1);
            DateTime previousMonthStart = firstDayOfCurrentMonth.AddMonths(-1);
            DateTime previousMonthEnd = firstDayOfCurrentMonth.AddDays(-1);
            return (previousMonthStart, previousMonthEnd);
        }

        public static int CalculateDiscountPercent(bool hasOrdersInPreviousMonth)
        {
            if (hasOrdersInPreviousMonth)
            {
                return 0;
            }

            return NoRecentOrdersDiscountPercent;
        }

        public static decimal CalculateDiscountedPrice(decimal basePrice, int discountPercent)
        {
            if (discountPercent <= 0)
            {
                return Math.Round(basePrice, 2, MidpointRounding.AwayFromZero);
            }

            decimal discountMultiplier = (100m - discountPercent) / 100m;
            decimal discountedPrice = basePrice * discountMultiplier;
            return Math.Round(discountedPrice, 2, MidpointRounding.AwayFromZero);
        }

        public static string GetStockStatusText(int totalQuantity)
        {
            if (totalQuantity > ManyStockThreshold)
            {
                return "много";
            }

            return "мало";
        }

        public static bool IsCriticalStock(int totalQuantity)
        {
            return totalQuantity <= CriticalStockThreshold;
        }
    }
}
