using System.ComponentModel.DataAnnotations.Schema;

namespace AIPoweredOnlineShop.Models;

public class AdminOrderViewModel
{
    public static IReadOnlyList<string> Statuses { get; } =
        ["Pending", "Processing", "Shipped", "Delivered"];

    public int Id { get; set; }
    public DateTime OrderDate { get; set; }
    public decimal TotalAmount { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Version { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? UserName { get; set; }

    [NotMapped]
    public List<OrderItem> Items { get; set; } = new();

    [NotMapped]
    public string? BadgeStyle => Status == "Shipped" ? "background-color: #6f42c1" : null;

    [NotMapped]
    public string BadgeClass => Status switch
    {
        "Pending" => "bg-warning text-dark",
        "Processing" => "bg-primary",
        "Shipped" => "text-white",
        "Delivered" => "bg-success",
        _ => "bg-secondary"
    };
}
