using AIPoweredOnlineShop.Models;

namespace AIPoweredOnlineShop.Services;

public static class DiscountPricing
{
    private static readonly TimeZoneInfo Israel = TimeZoneInfo.FindSystemTimeZoneById("Asia/Jerusalem");
    public static DateOnly Today => DateOnly.FromDateTime(
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, Israel));

    public static bool Active(Product product, DateOnly day) =>
        product.DiscountPercentage.HasValue &&
        product.DiscountStartDate <= day && product.DiscountEndDate >= day;

    public class PricedProduct
    {
        public required Product Product { get; init; }
        public decimal Price { get; init; }
    }

    // PostgreSQL round(numeric, 2) rounds midpoint ties away from zero.
    public static IQueryable<PricedProduct> WithPrices(IQueryable<Product> products, DateOnly day) =>
        products.Select(p => new PricedProduct
        {
            Product = p,
            Price = p.DiscountPercentage.HasValue && p.DiscountStartDate <= day && p.DiscountEndDate >= day
                ? Math.Round(p.Price * (100m - p.DiscountPercentage.Value) / 100m, 2)
                : p.Price
        });

    public static decimal UnitPrice(Product product, DateOnly day) =>
        Active(product, day)
            ? decimal.Round(product.Price * (100m - product.DiscountPercentage!.Value) / 100m,
                2, MidpointRounding.AwayFromZero)
            : product.Price;
}
