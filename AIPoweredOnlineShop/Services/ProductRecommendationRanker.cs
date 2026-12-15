using System.Text.RegularExpressions;
using AIPoweredOnlineShop.Models;

namespace AIPoweredOnlineShop.Services;

internal static class ProductRecommendationRanker
{
    private const string CategoryWords = @"smart\s*phones?|phones?|laptops?|notebooks?|headphones?|monitors?";

    private static string CategoryName(string value) => value.Trim().ToLowerInvariant() switch
    {
        "phone" or "phones" or "smart phone" or "smart phones" or "smartphone" or "smartphones" => "Smartphones",
        "notebook" or "notebooks" or "laptop" or "laptops" => "Laptops",
        "headphone" or "headphones" => "Headphones",
        "monitor" or "monitors" => "Monitors",
        _ => value.Trim()
    };

    // Only short, complete catalog commands can bypass semantic classification.
    internal static ShoppingQuery? CategoryComparison(AssistantRequest input)
    {
        var command = Regex.Match(input.Question.Trim(),
            $@"^(?:please\s+)?compare\s+(?:(?:two|2)\s+)?({CategoryWords})[.!?]*$", RegexOptions.IgnoreCase);
        if (!command.Success) return null;
        return new(CategoryName(command.Groups[1].Value), null, null, false, false, null,
            [], [], [], "compare", 2, [], "balanced", false, false);
    }

    private static int Score(CatalogItem p, string priority)
    {
        var s = p.Specs;
        if (p.Category == "Headphones")
            return s.Attributes.Count + Math.Min(7, s.Battery / 10);
        if (p.Category == "Monitors")
            return s.Attributes.Count + Math.Min(6, s.Hertz / 60);
        if (p.Category == "Smartphones")
            return s.Attributes.Count + s.Ram / 4 + s.Storage / 128 + s.Hertz / 60;
        // Evidence of useful capacity, not a benchmark or a claim about CPU speed.
        return (s.Attributes.ContainsKey("Processor") ? 3 : 0)
            + (s.Attributes.ContainsKey("Graphics") ? (priority == "gaming" ? 12 : 4) : 0)
            + Math.Min(8, s.Ram / 8) + Math.Min(6, s.Storage / 256)
            + Math.Min(6, s.Hertz / 60) + Math.Min(6, s.Battery / 10);
    }

    private static int Preference(CatalogItem product, ShoppingQuery q)
    {
        // Model suggestions influence relevance only after all catalog checks pass.
        int index = Array.IndexOf(q.Picks, product.Id);
        return index < 0 ? 0 : 2 - index;
    }

    private static CatalogItem[] ComparisonPair(IEnumerable<CatalogItem> ranked)
    {
        var options = ranked.ToArray();
        if (options.Length < 2) return options;
        var first = options[0];
        var fields = first.Specs.Attributes;
        var second = options.Skip(1)
            .OrderByDescending(p => p.Specs.Attributes.Count(a =>
                fields.TryGetValue(a.Key, out var value) && value != a.Value))
            .ThenByDescending(p => p.Specs.Attributes.Keys.Count(fields.ContainsKey))
            .First();
        return [first, second];
    }

    private static string? Improvement(CatalogItem p, CatalogItem[] baseline)
    {
        var s = p.Specs;
        var metrics = new (string Label, int Value, Func<Hardware, int> Read)[]
        {
            ("RAM", s.Ram, x => x.Ram), ("Storage", s.Storage, x => x.Storage),
            ("Refresh rate", s.Hertz, x => x.Hertz), ("Battery", s.Battery, x => x.Battery)
        };
        var gains = new List<string>();
        foreach (var metric in metrics)
        {
            var values = baseline.Select(x => metric.Read(x.Specs)).ToArray();
            if (metric.Value > 0 && metric.Value < values.Max()) return null;
            if (values.Min() > 0 && metric.Value > values.Max())
                gains.Add($"{metric.Label}: {s.Attributes[metric.Label]}");
        }
        return gains.Count == 0 ? null : "Higher than the previous selection — " + string.Join(", ", gains) + ".";
    }

    private static ShoppingQuery ResolveSelection(AssistantRequest request, ShoppingQuery query, string question)
    {
        // Only override clarification for unambiguous choices with no extra, unparsed constraints.
        bool clearChoice = Regex.IsMatch(question,
            @"^which(?: one| of (?:these|them))? (?:would you recommend|do you recommend|should I (?:buy|choose|pick)|is (?:better|best|cheaper|cheapest))(?: for (?:gaming|programming|work|studying))?(?:,? (?:and )?why)?[?!.]*$",
            RegexOptions.IgnoreCase);
        if (!clearChoice && query.Intent != "choose_best") return query;

        bool gaming = Regex.IsMatch(question, @"\bgaming\b");
        bool cheapest = Regex.IsMatch(question, @"\b(cheaper|cheapest)\b");
        return query with
        {
            Intent = "choose_best",
            FollowUp = true,
            Limit = 1,
            Priority = cheapest ? "cheapest" : gaming ? "gaming" : query.Priority,
            Features = gaming
                ? query.Features.Where(f => !string.Equals(f, "gaming", StringComparison.OrdinalIgnoreCase)).ToArray()
                : query.Features
        };
    }

    internal static AssistantResponse Select(AssistantRequest request, ShoppingQuery q, List<CatalogItem> catalog)
    {
        var clarify = new AssistantResponse("Which products or specifications should I focus on? You can give me a model name or a budget in ₪.", []);
        var unavailable = new AssistantResponse("I couldn't verify a current in-stock match. Try another model or adjust your requirements.", []);
        var question = request.Question.Trim().ToLowerInvariant();
        if (q.Intent == "out_of_scope")
            return new("I specialize in TechZone shopping. I can help you find electronics, compare models or check prices and specifications.", []);
        if (q.Features == null || q.RequestedSpec == null || q.RequestedSpec.Length > 80) return clarify;
        catalog = catalog.Where(p => p.StockQuantity > 0).ToList();
        bool explicitCompare = Regex.IsMatch(question, @"\b(compare|comparison|versus|vs|differences?)\b");
        if (!explicitCompare && request.PreviousIds.Length > 0)
            q = ResolveSelection(request, q, question);
        if (q.Category == null || q.Minimum < 0 || q.Maximum < 0 || q.Minimum > q.Maximum ||
            q.Limit < 1 || q.MinRamGB <= 0 || q.Features is null or { Length: > 12 } ||
            q.Names is null or { Length: > 3 } || q.Positions is null or { Length: > 3 } ||
            q.Picks is null or { Length: > 3 } || q.Features.Concat(q.Names)
                .Any(t => string.IsNullOrWhiteSpace(t) || t.Length > 120 || !t.Any(char.IsLetterOrDigit)))
            return clarify;

        var intent = q.Intent;
        var categories = Regex.Matches(question, $@"\b({CategoryWords})\b")
            .Select(m => CategoryName(m.Value)).Distinct().ToArray();
        if (explicitCompare && intent is "search" or "recommend" or "explain")
            intent = "compare";
        bool compare = intent == "compare";
        // A verbatim model in the current turn outranks inferred picks and stale references.
        var named = catalog.Where(p => ProductSpecificationParser.Contains(question, p.Name))
            .OrderBy(p => question.IndexOf(p.Name, StringComparison.OrdinalIgnoreCase)).ToArray();
        if (compare && named.Length == 2 && q.Names.Length == 0)
            q = q with { Names = named.Select(p => p.Name).ToArray(), Positions = [], FollowUp = false };
        if (compare && named.Length == 1 && q.Names.Length == 0) return clarify;
        if (compare && !q.FollowUp && q.Names.Any(name =>
            !ProductSpecificationParser.Contains(question, name) &&
            !named.Any(p => ProductSpecificationParser.Contains(p.Name, name)))) return clarify;
        bool categoryComparison = compare && categories.Length == 1 && q.Names.Length == 0
            && q.Positions.Length == 0 && !Regex.IsMatch(question, @"\b(those|these|previous|them)\b");
        if (categoryComparison) q = q with { FollowUp = false };
        bool choosing = intent == "choose_best";
        bool higher = question.Contains("more expensive") || q.MoreExpensive;
        bool cheaper = Regex.IsMatch(question, @"\b(cheaper|less expensive|lower price)\b");
        if (!choosing && !compare && !explicitCompare && q.FollowUp && request.PreviousIds.Length > 0)
        {
            if (Regex.IsMatch(question, @"\b(upgrade|more powerful|better (stats|specs|specifications|performance))\b"))
                intent = "upgrade";
            else if (cheaper) intent = "cheaper";
            else if (higher || question.Contains("different options")) intent = "alternatives";
        }
        if (intent == "greeting")
            return new("What are you shopping for? I can match a budget, find specific hardware or compare products.", []);
        if (intent is not ("recommend" or "search" or "upgrade" or "alternatives" or "cheaper"
            or "refine" or "compare" or "explain" or "choose_best")) return clarify;

        var byId = catalog.ToDictionary(p => p.Id);
        bool changing = intent is "upgrade" or "alternatives" or "cheaper";
        bool continuing = q.FollowUp || changing || choosing || q.Positions.Length > 0;
        var prior = continuing ? request.PreviousIds : [];
        if (q.Positions.Any(i => i < 1 || i > prior.Length)) return clarify;
        var references = q.Positions.Length == 0 ? prior : q.Positions.Select(i => prior[i - 1]).ToArray();
        var baseline = references.Where(byId.ContainsKey).Select(id => byId[id]).ToArray();
        bool usePrevious = choosing || q.Positions.Length > 0 || (q.FollowUp && q.Names.Length == 0
            && intent is "compare" or "explain");
        if (usePrevious && references.Length == 0) return clarify;
        if ((changing || usePrevious) && references.Length != baseline.Length) return unavailable;
        if (changing && baseline.Length == 0) return clarify;

        var category = CategoryName(q.Category);
        if (categories.Length == 1) category = categories[0];
        else if ((changing || q.FollowUp) && category.Length == 0 &&
                 baseline.Select(p => p.Category).Distinct().Count() == 1)
            category = baseline[0].Category;

        bool saleOnly = q.SaleOnly || Regex.IsMatch(question, @"\b(on sale|discounted|deals only)\b");
        var pool = (choosing ? baseline.AsEnumerable() : catalog)
            .Where(p => (!saleOnly || p.OriginalPrice.HasValue) && (category.Length == 0 ||
            p.Category.Equals(category, StringComparison.OrdinalIgnoreCase))
            && ProductSpecificationParser.Matches(p, q, question)).ToList();

        if (changing)
        {
            pool.RemoveAll(p => prior.Contains(p.Id));
            if (higher) pool.RemoveAll(p => p.Price <= baseline.Max(x => x.Price));
            if (intent == "cheaper" || cheaper) pool.RemoveAll(p => p.Price >= baseline.Min(x => x.Price));
            if (intent == "upgrade")
            {
                pool.RemoveAll(p => baseline.Any(x => x.Category != p.Category) || Improvement(p, baseline) == null);
                if (pool.Count == 0)
                    return new("I couldn't verify a further upgrade with those limits. Which matters most to you: memory, storage, graphics or price?", []);
            }
        }

        var pinned = new List<CatalogItem>();
        if (compare && !usePrevious && q.Names.Length == 0 && category.Length == 0)
            return clarify;
        if (compare && q.Names.Length == 1 && !usePrevious) return clarify;
        if (usePrevious && !changing && intent is "compare" or "explain")
        {
            if (baseline.Any(p => !pool.Contains(p))) return unavailable;
            pinned.AddRange(baseline);
        }
        foreach (var name in q.Names)
        {
            var matches = pool.Where(p => ProductSpecificationParser.Contains(p.Name, name)).ToList();
            if (matches.Count == 0) return unavailable;
            if (q.Names.Length == 1 && pinned.Count == 0 && !compare && intent != "explain")
                pool = matches;
            else
            {
                var exact = matches.Find(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
                if (matches.Count > 1 && exact == null) return clarify;
                pinned.Add(exact ?? matches[0]);
            }
        }

        // Explicit names constrain the selection but must not bypass suitability ranking.
        if (choosing && pinned.Count > 0)
        {
            pool = pinned.DistinctBy(p => p.Id).ToList();
            pinned.Clear();
        }
        bool gamingChoice = choosing && q.Priority == "gaming";
        if (gamingChoice && pool.Count > 0 && pool.All(p => p.Category == "Laptops"))
        {
            pool.RemoveAll(p => !p.Specs.Attributes.ContainsKey("Graphics"));
            if (pool.Count == 0)
                return new("The listed specifications don't identify a GPU for these laptops. I can't verify a gaming advantage. Would you like to see other laptops?", []);
        }
        if (compare && pinned.Count != pinned.DistinctBy(p => p.Id).Count()) return clarify;
        if (named.Any(p => !pool.Contains(p) || pinned.Count > 0 && !pinned.Contains(p))) return unavailable;
        if (!compare && !changing && !choosing && !usePrevious && named.Length > 0)
            pool = named.ToList();
        if (!compare && !usePrevious && named.Length == 0 && q.Names.Length == 0 && q.Picks.Length > 0)
        {
            pool.RemoveAll(p => !q.Picks.Contains(p.Id));
            if (pool.Count == 0) return unavailable;
        }
        bool cheap = q.Priority == "cheapest" || question.Contains("cheapest");
        var ranked = pool.OrderByDescending(p => cheap ? 0 : q.Priority == "discount"
                ? p.OriginalPrice is > 0 ? (p.OriginalPrice.Value - p.Price) / p.OriginalPrice.Value : 0
                : Score(p, q.Priority) + (choosing ? 0 : Preference(p, q)))
            .ThenBy(p => cheap ? p.Price : 0)
            .ThenByDescending(p => Preference(p, q))
            .ThenBy(p => p.Price).ThenBy(p => p.Id);
        int limit = compare ? 2 : Math.Min(q.Limit, 3);
        if (compare && pinned.Count > 0) limit = Math.Min(3, pinned.Count);
        var chosen = compare && pinned.Count == 0 ? ComparisonPair(ranked)
            : (pinned.Count > 0 ? pinned.AsEnumerable() : ranked).DistinctBy(p => p.Id).Take(limit).ToArray();
        if (compare && chosen.Length < 2)
            return new("I couldn't verify two distinct in-stock products matching your request. Try another category or adjust your filters.", []);
        if (chosen.Length == 0) return unavailable;

        string Reason(CatalogItem p)
        {
            if (intent == "upgrade") return Improvement(p, baseline)!;
            if (intent == "cheaper") return $"₪{baseline.Min(x => x.Price) - p.Price:N2} below the lowest referenced price.";
            if (cheap && p.Price == pool.Min(x => x.Price)) return "Lowest current price among the matching products.";
            if (p.OriginalPrice is decimal original && original > p.Price && q.Priority == "discount")
                return $"Current saving: ₪{original - p.Price:N2}.";
            var s = p.Specs;
            if (s.Attributes.TryGetValue("Graphics", out var graphics))
                return gamingChoice
                    ? $"Its listed {graphics} handles 3D rendering in games. That's the key specification behind my pick."
                    : $"Graphics option: {graphics} is explicitly listed for this model.";
            if (s.Ram > 0 && s.Storage > 0)
                return $"For multitasking and local files: {s.Ram}GB RAM and {s.Attributes["Storage"]}.";
            if (s.Hertz > 0) return $"For smooth motion: a listed refresh rate of {s.Hertz}Hz.";
            if (s.Battery > 0) return $"For longer listening sessions: listed battery life of {s.Battery} hours.";
            return string.IsNullOrWhiteSpace(p.Description) ? $"Available in {p.Category}." : p.Description;
        }

        var message = intent switch
        {
            "choose_best" when gamingChoice => $"For gaming, I'd pick the {chosen[0].Name} from your previous options.",
            "choose_best" when cheap => $"The {chosen[0].Name} has the lowest current price among those matches.",
            "choose_best" => $"Of those options, I'd recommend the {chosen[0].Name}.",
            "compare" => "Here's how the available models compare at current prices.",
            "upgrade" => "I found these upgrades with higher verified specifications.",
            "cheaper" => "These options cost less than your previous selection.",
            "alternatives" => "Here are different options that meet your criteria.",
            "explain" => "Here's what stands out in the listed specifications.",
            _ when cheap => "Here are the lowest priced matches.",
            _ when category == "Laptops" => "Here are my laptop picks. Are you mainly using it for work, studying or gaming?",
            _ => "These options match your request. Tell me what you'd like to change."
        };
        var field = q.RequestedSpec.Trim();
        if (field.Length > 0)
        {
            message = string.Join(" ", chosen.Select(p =>
            {
                var value = field.ToLowerInvariant() switch
                {
                    "stock" or "availability" => $"{p.StockQuantity} in stock",
                    "price" => $"₪{p.Price:N2}",
                    _ => p.Specs.Attributes.GetValueOrDefault(field)
                };
                return value == null ? $"{p.Name}: {field} is not specified in TechZone's catalog."
                    : $"{p.Name} — {field}: {value}.";
            }));
        }
        return new(message, chosen.Select(p => new AssistantProduct(p.Id, p.Name, p.Category,
            p.Specifications, p.Price, p.OriginalPrice, p.ImageUrl, Reason(p), p.Specs.Attributes,
            p.StockQuantity)).ToArray(), compare, continuing);
    }
}
