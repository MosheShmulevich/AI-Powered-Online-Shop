using System.Globalization;
using System.Text.RegularExpressions;

namespace AIPoweredOnlineShop.Services;

public sealed record CatalogItem(int Id, string Name, string Category, decimal Price,
    decimal? OriginalPrice, string Specifications, string ImageUrl, string Description, int StockQuantity)
{
    internal Hardware Specs { get; } = ProductSpecificationParser.Parse(Specifications);
}

internal sealed record Hardware(int Ram, int Storage, int Hertz, int Battery,
    Dictionary<string, string> Attributes);

internal static class ProductSpecificationParser
{
    private static int Number(string text, string pattern) =>
        int.TryParse(Regex.Match(text, pattern, RegexOptions.IgnoreCase).Groups[1].Value,
            out var value) ? value : 0;

    internal static Hardware Parse(string text)
    {
        var attributes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        void Extract(string label, string pattern)
        {
            var match = Regex.Match(text, pattern, RegexOptions.IgnoreCase);
            if (match.Success) attributes[label] = match.Value.Trim();
        }
        Extract("Screen size", @"\b\d+(?:\.\d+)?[ -]?inch(?:es)?\b");
        Extract("Display", @"\b(AMOLED|OLED|IPS(?: Black)?|LCD|VA|TN)\b");
        Extract("Resolution", @"\b(4K(?: UHD)?|UHD|QHD|Full HD|FHD|1080p|1440p|2160p)\b");
        Extract("Response time", @"\b\d+(?:\.\d+)?\s*ms\b");
        Extract("Connectivity", @"\b(Bluetooth(?: \d+(?:\.\d+)?)?|Wireless|Wired)\b");
        Extract("ANC", @"(?:^|(?<=,))\s*(?:ANC|Active Noise Cancel(?:l)?ation)(?=,|$)");
        Extract("Ports", @"\bUSB-C(?: Hub| charging)?\b");
        int ram = Number(text, @"\b(\d+)\s*GB\s*RAM\b");
        int storage = 0;
        int hz = Number(text, @"\b(\d+)\s*Hz\b");
        int battery = Number(text, @"\b(\d+)[ -]hours?\b");
        foreach (var part in text.Split(',', StringSplitOptions.TrimEntries))
        {
            var capacity = Regex.Match(part, @"^(\d{1,5})\s*(GB|TB)(?:\s+(?:SSD|HDD|storage))?$",
                RegexOptions.IgnoreCase);
            if (capacity.Success)
            {
                storage = int.Parse(capacity.Groups[1].Value, CultureInfo.InvariantCulture)
                    * (capacity.Groups[2].Value.Equals("TB", StringComparison.OrdinalIgnoreCase) ? 1024 : 1);
                attributes["Storage"] = part;
            }
            else if (Regex.IsMatch(part, @"^(Intel|AMD Ryzen|Apple M|A\d+ chip|Tensor|Snapdragon)", RegexOptions.IgnoreCase))
                attributes["Processor"] = part;
            else if (Regex.IsMatch(part, @"\b(RTX|GTX|Radeon)\b", RegexOptions.IgnoreCase))
                attributes["Graphics"] = part;
        }
        if (ram > 0) attributes["RAM"] = $"{ram}GB";
        if (hz > 0) attributes["Refresh rate"] = $"{hz}Hz";
        if (battery > 0) attributes["Battery"] = $"{battery} hours";
        return new(ram, storage, hz, battery, attributes);
    }

    private static string Normalize(string text)
    {
        var words = Regex.Replace(text.ToLowerInvariant(), @"[^\p{L}\d.]+", " ").Trim(' ', '.');
        return Regex.Replace(words, @"(?<=\d) (?=gb|tb|hz|inch|ms)", "");
    }

    internal static bool Contains(string text, string term) =>
        (" " + Normalize(text) + " ").Contains(" " + Normalize(term) + " ", StringComparison.Ordinal);

    internal static bool Matches(CatalogItem p, ShoppingQuery q, string question)
    {
        if (q.Minimum > p.Price || q.Maximum < p.Price || (q.StrictMaximum && p.Price == q.Maximum)
            || q.SaleOnly && p.OriginalPrice == null || q.MinRamGB > p.Specs.Ram)
            return false;

        // Independently enforce explicit numeric limits even when omitted from the model output.
        foreach (Match match in Regex.Matches(question,
            @"\b(under|below|less than|up to|at most|budget of|max(?:imum)?|over|above|more than)\s*(?:₪|ILS)?\s*(\d[\d,]*(?:\.\d+)?)\b(?!\s*(?:GB|TB|Hz|inch))",
            RegexOptions.IgnoreCase))
        {
            if (!decimal.TryParse(match.Groups[2].Value, NumberStyles.Number, CultureInfo.InvariantCulture, out var bound))
                return false;
            bool valid = match.Groups[1].Value.ToLowerInvariant() switch
            {
                "under" or "below" or "less than" => p.Price < bound,
                "above" or "over" or "more than" => p.Price > bound,
                _ => p.Price <= bound
            };
            if (!valid) return false;
        }

        foreach (Match m in Regex.Matches(question,
            @"\b(?:(at least|minimum|exactly|at most|up to|under|more than|over)\s+)?(\d{1,5})\s*(GB|TB|Hz)(?:\s*(RAM|SSD|HDD|storage))?\b",
            RegexOptions.IgnoreCase))
        {
            int amount = int.Parse(m.Groups[2].Value, CultureInfo.InvariantCulture);
            var unit = m.Groups[3].Value.ToUpperInvariant();
            var kind = m.Groups[4].Value.ToUpperInvariant();
            if (kind == "" && unit == "GB") continue; // RAM or disk: use structured criteria.
            if (kind is "SSD" or "HDD" && !Contains(p.Specifications, kind)) return false;
            int actual = unit == "HZ" ? p.Specs.Hertz : kind == "RAM" ? p.Specs.Ram : p.Specs.Storage;
            if (unit == "TB") amount *= 1024;
            bool meetsLimit = m.Groups[1].Value.ToLowerInvariant() switch
            {
                "exactly" => actual == amount,
                "at most" or "up to" => actual <= amount,
                "under" => actual < amount,
                "more than" or "over" => actual > amount,
                _ => actual >= amount
            };
            if (actual == 0 || !meetsLimit) return false;
        }
        // Enforce explicit, unambiguous technology terms even if omitted by the model.
        if (q.Intent != "explain" && q.RequestedSpec.Length == 0 &&
            !(q.Intent == "compare" && q.Names.Length > 0) &&
            !Regex.IsMatch(question, @"\b(or|without|avoid|not|no)\b", RegexOptions.IgnoreCase))
        {
            foreach (Match feature in Regex.Matches(question,
                @"\b(?:AMOLED|OLED|ANC|Bluetooth|QHD|UHD|IPS|RTX\s*\d{4}|GTX\s*\d{4})\b",
                RegexOptions.IgnoreCase))
            {
                if (!Contains(p.Specifications, feature.Value) && !Contains(p.Name, feature.Value))
                    return false;
            }
        }
        return q.Features.All(term => Contains(p.Specifications, term) || Contains(p.Name, term)
            || Contains(p.Description, term));
    }
}
