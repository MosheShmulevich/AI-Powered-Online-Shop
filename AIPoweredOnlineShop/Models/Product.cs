
namespace AIPoweredOnlineShop.Models
{
    public class Product
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public decimal Price { get; set; }

        public decimal? DiscountPercentage { get; set; }
        public DateOnly? DiscountStartDate { get; set; }
        public DateOnly? DiscountEndDate { get; set; }

        public int StockQuantity { get; set; }

        public string Specifications { get; set; } = string.Empty;

        public string ImageUrl { get; set; } = string.Empty;

        public int CategoryId { get; set; }

        public Category Category { get; set; } = null!;

        // False means hidden from customers, not deleted from the database.
        public bool IsActive { get; set; } = true;
        public bool IsRemoved { get; set; }
    }
}
