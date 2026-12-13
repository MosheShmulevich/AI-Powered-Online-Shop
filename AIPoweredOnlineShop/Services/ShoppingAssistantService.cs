using System.Text.RegularExpressions;
using AIPoweredOnlineShop.Data;
using AIPoweredOnlineShop.Models;
using Microsoft.EntityFrameworkCore;

namespace AIPoweredOnlineShop.Services;

public sealed class ShoppingAssistantService(ApplicationDbContext db, OpenAIService ai)
{
    private static readonly AssistantResponse Clarify = new(
        "Please specify a category, budget in ₪, or the exact product names to compare.", []);
    private static readonly AssistantResponse NoMatch = new(
        "I couldn't verify an in-stock match for those requirements. Try a different model or budget.", []);

    // Normalize spacing and units without treating 8GB as a match for 128GB.
    private static string Normalize(string value)
    {
        var words = Regex.Replace(value.ToLowerInvariant(), @"[^\p{L}\d.]+", " ").Trim();
        return Regex.Replace(words, @"(?<=\d) (?=gb|tb|hz|inch|ms)", "");
    }

    private static bool ContainsTerm(string text, string term) =>
        (" " + Normalize(text) + " ").Contains(" " + Normalize(term) + " ", StringComparison.Ordinal);

    private static bool Matches(Product p, ShoppingQuery query)
    {
        if (query.MinRamGB is int minimum)
        {
            var ram = Regex.Match(p.Specifications, @"\b(\d+)\s*GB\s+RAM\b", RegexOptions.IgnoreCase);
            if (!int.TryParse(ram.Groups[1].Value, out int amount) || amount < minimum)
                return false;
        }

        return query.Features.All(term => ContainsTerm(p.Specifications, term) ||
            ContainsTerm(p.Name, term) || ContainsTerm(p.Description, term));
    }

    public async Task<AssistantResponse> AnswerAsync(AssistantRequest input, CancellationToken token)
    {
        var q = await ai.ParseAsync(input.Question.Trim(), input.PreviousIds.Length, token);
        if (q.Intent is not ("search" or "compare") || q.Category is null or { Length: > 100 } ||
            q.Minimum < 0 || q.Maximum < 0 || q.Minimum > q.Maximum || q.MinRamGB <= 0 ||
            q.Features is null or { Length: > 12 } || q.Names is null or { Length: > 3 } ||
            q.Positions is null or { Length: > 3 } || q.Limit < 1 ||
            q.Positions.Any(i => i < 1 || i > input.PreviousIds.Length) ||
            q.Features.Concat(q.Names).Any(s => string.IsNullOrWhiteSpace(s) ||
                s.Length > 120 || Normalize(s).Length == 0))
            return Clarify;

        var day = DiscountPricing.Today;
        var eligible = db.Products.AsNoTracking().Include(p => p.Category)
            .Where(p => p.IsActive && p.StockQuantity > 0);
        if (!string.IsNullOrWhiteSpace(q.Category))
        {
            var category = q.Category.Trim().ToLowerInvariant();
            eligible = eligible.Where(p => p.Category.Name.ToLower() == category);
        }

        var priced = DiscountPricing.WithPrices(eligible, day);
        if (q.Minimum is decimal min)
            priced = priced.Where(row => row.Price >= min);
        if (q.Maximum is decimal max)
            priced = q.StrictMaximum ? priced.Where(row => row.Price < max)
                                     : priced.Where(row => row.Price <= max);

        var candidates = new List<Product>();
        await foreach (var product in priced.OrderBy(row => row.Price).ThenBy(row => row.Product.Id)
            .Select(row => row.Product).AsAsyncEnumerable().WithCancellation(token))
        {
            if ((!q.SaleOnly || DiscountPricing.Active(product, day)) && Matches(product, q))
                candidates.Add(product);
        }

        var selected = new List<Product>();
        foreach (var position in q.Positions)
        {
            var previous = candidates.Find(p => p.Id == input.PreviousIds[position - 1]);
            if (previous == null) return NoMatch;
            selected.Add(previous);
        }
        foreach (var name in q.Names)
        {
            var matches = candidates.Where(p => ContainsTerm(p.Name, name)).ToList();
            if (matches.Count == 0) return NoMatch;
            if (q.Names.Length > 1 || q.Positions.Length > 0)
            {
                var exact = matches.Find(p => Normalize(p.Name) == Normalize(name));
                if (matches.Count > 1 && exact == null) return Clarify;
                selected.Add(exact ?? matches[0]);
            }
            else selected.AddRange(matches);
        }

        bool compare = q.Intent == "compare";
        var products = (selected.Count == 0 ? candidates : selected)
            .DistinctBy(p => p.Id)
            .Take(compare ? 3 : Math.Min(3, q.Limit))
            .Select(p => new AssistantProduct(p.Id, p.Name, p.Category.Name, p.Specifications,
                DiscountPricing.UnitPrice(p, day), DiscountPricing.Active(p, day) ? p.Price : null,
                p.ImageUrl)).ToArray();

        if (products.Length == 0) return NoMatch;
        if (compare && products.Length < 2)
            return new("I need at least two matching products for a comparison.", []);
        return new(compare ? "Compare these in-stock products." : "Here are the in-stock matches.",
            products, compare);
    }
}
