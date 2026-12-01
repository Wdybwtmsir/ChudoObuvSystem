namespace ChudoObuvApp.Models
{
    public class CategoryItem
    {
        public int CategoryId { get; set; }

        public string CategoryName { get; set; } = string.Empty;

        public override string ToString()
        {
            return CategoryName;
        }
    }
}
