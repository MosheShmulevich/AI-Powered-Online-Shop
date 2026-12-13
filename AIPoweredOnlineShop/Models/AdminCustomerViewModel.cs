namespace AIPoweredOnlineShop.Models;

public class AdminCustomerViewModel
{
    public required string Id { get; init; }
    public string? Email { get; init; }
    public string? UserName { get; init; }
    public bool EmailConfirmed { get; init; }
    public int OrderCount { get; init; }
    public IReadOnlyList<AdminOrderViewModel> Orders { get; set; } = [];
}
