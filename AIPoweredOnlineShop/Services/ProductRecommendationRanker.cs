using System.Text.RegularExpressions;
using AIPoweredOnlineShop.Models;

namespace AIPoweredOnlineShop.Services;

internal static class ProductRecommendationRanker
{
    private static int Score(CatalogItem p, string priority)
    {
        var s = p.Specs;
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
        if (q.Features == null) return clarify;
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
        bool choosing = intent == "choose_best";
        bool higher = question.Contains("more expensive") || q.MoreExpensive;
        bool cheaper = Regex.IsMatch(question, @"\b(cheaper|less expensive|lower price)\b");
        if (!choosing && !explicitCompare && request.PreviousIds.Length > 0)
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
        var prior = request.PreviousIds;
        bool changing = intent is "upgrade" or "alternatives" or "cheaper";
        if (q.Positions.Any(i => i < 1 || i > prior.Length)) return clarify;
        var references = q.Positions.Length == 0 ? prior : q.Positions.Select(i => prior[i - 1]).ToArray();
        var baseline = references.Where(byId.ContainsKey).Select(id => byId[id]).ToArray();
        bool usePrevious = choosing || q.Positions.Length > 0 || (q.FollowUp && q.Names.Length == 0
            && intent is "compare" or "explain");
        if (usePrevious && references.Length == 0) return clarify;
        if ((changing || usePrevious) && references.Length != baseline.Length) return unavailable;
        if (changing && baseline.Length == 0) return clarify;

        var category = q.Category.Trim();
        var explicitCategories = catalog.Select(p => p.Category).Distinct()
            .Where(c => ProductSpecificationParser.Contains(question, c) ||
                ProductSpecificationParser.Contains(question, c.TrimEnd('s'))).ToArray();
        if (explicitCategories.Length == 1) category = explicitCategories[0];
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
        if (usePrevious && !changing && intent is "compare" or "explain")
        {
            if (baseline.Any(p => !pool.Contains(p))) return unavailable;
            pinned.AddRange(baseline);
        }
        foreach (var name in q.Names)
        {
            var matches = pool.Where(p => ProductSpecificationParser.Contains(p.Name, name)).ToList();
            if (matches.Count == 0) return unavailable;
            if (q.Names.Length == 1 && pinned.Count == 0 && intent != "explain")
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
        bool compare = intent == "compare";
        bool cheap = q.Priority == "cheapest" || question.Contains("cheapest");
        var ranked = pool.OrderByDescending(p => cheap ? 0 : q.Priority == "discount"
                ? p.OriginalPrice is > 0 ? (p.OriginalPrice.Value - p.Price) / p.OriginalPrice.Value : 0
                : Score(p, q.Priority) + (choosing ? 0 : Preference(p, q)))
            .ThenBy(p => cheap ? p.Price : 0)
            .ThenByDescending(p => Preference(p, q))
            .ThenBy(p => p.Price).ThenBy(p => p.Id);
        int limit = compare ? Math.Clamp(q.Limit, 2, 3) : Math.Min(q.Limit, 3);
        if (compare && pinned.Count > 0) limit = Math.Min(3, pinned.Count);
        var chosen = (pinned.Count > 0 ? pinned.AsEnumerable() : ranked)
            .DistinctBy(p => p.Id).Take(limit).ToArray();
        if (chosen.Length == 0) return unavailable;
        if (compare && chosen.Length < 2) return new("I need two available matches to compare. Which models should I use?", []);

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
        return new(message, chosen.Select(p => new AssistantProduct(p.Id, p.Name, p.Category,
            p.Specifications, p.Price, p.OriginalPrice, p.ImageUrl, Reason(p), p.Specs.Attributes)).ToArray(), compare);
    }
}
