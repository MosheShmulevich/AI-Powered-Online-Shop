
using Microsoft.EntityFrameworkCore;

namespace AIPoweredOnlineShop.Models
{
    [Index(nameof(CheckoutToken), IsUnique = true)]
    public class Order
    {
        public int Id { get; set; }

        public string UserId { get; set; } = string.Empty;

        public string CheckoutToken { get; set; } = string.Empty;

        public DateTime OrderDate { get; set; } = DateTime.UtcNow;

        public decimal TotalAmount { get; set; }

        public string Status { get; set; } = "Pending";

        public List<OrderItem> Items { get; set; } = new();
    }
}
