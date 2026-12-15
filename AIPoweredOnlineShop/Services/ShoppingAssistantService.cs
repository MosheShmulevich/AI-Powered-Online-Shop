using AIPoweredOnlineShop.Data;
using AIPoweredOnlineShop.Models;
using Microsoft.EntityFrameworkCore;

namespace AIPoweredOnlineShop.Services;

public sealed class ShoppingAssistantService(ApplicationDbContext db, OpenAIService ai)
{
    private async Task<List<CatalogItem>> CatalogAsync(CancellationToken token)
    {
        var day = DiscountPricing.Today;
        var products = await db.Products.AsNoTracking()
            .Where(p => p.IsActive && !p.IsRemoved && p.StockQuantity > 0)
            .Include(p => p.Category)
            .OrderBy(p => p.Id)
            .ToListAsync(token);

        return products.Select(p => new CatalogItem(p.Id, p.Name, p.Category.Name,
            DiscountPricing.UnitPrice(p, day), DiscountPricing.Active(p, day) ? p.Price : null,
            p.Specifications, p.ImageUrl, p.Description, p.StockQuantity)).ToList();
    }

    public async Task<AssistantResponse> AnswerAsync(AssistantRequest input, CancellationToken token)
    {
        var catalog = await CatalogAsync(token);
        var comparison = ProductRecommendationRanker.CategoryComparison(input);
        if (comparison != null)
            return ProductRecommendationRanker.Select(input, comparison, catalog);
        if (!ai.Configured) throw new InvalidOperationException("Assistant unavailable.");
        if (catalog.Count == 0)
            return new("No products are currently in stock. Please check back later.", []);

        var criteria = await ai.ParseAsync(input, catalog, token);
        // Inventory and offers may have changed during the external request.
        var current = await CatalogAsync(token);
        return ProductRecommendationRanker.Select(input, criteria, current);
    }
}
