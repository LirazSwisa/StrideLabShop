using System.Globalization;
using System.Text.RegularExpressions;
using StrideLabShop.Models;

namespace StrideLabShop.Services;

// "Catalog Smart Mode": answers without any AI, using keywords and the live product list.
// Deterministic: the same question and the same catalog always give the same answer.
public static class CatalogRecommender
{
    private const int MaxResults = 4;

    // For each category name in the database: how to say it in a sentence, and the words that point to it.
    private static readonly Dictionary<string, (string Label, string[] Keywords)> CategoryHints = new()
    {
        ["Running Shoes"] = ("running shoes", ["shoe", "sneaker", "trainer", "footwear"]),
        ["GPS Watches & Trackers"] = ("watches and trackers", ["watch", "watches", "tracker", "gps", "smartwatch"]),
        ["Running Apparel"] = ("clothing items", ["apparel", "clothes", "clothing", "wear", "shirt", "top", "short", "jacket", "sock", "tight", "legging", "cap", "hat"]),
        ["Fitness & Recovery Gear"] = ("fitness and recovery products", ["recovery", "recover", "massage", "massager", "sore", "stretching", "yoga", "roller", "band", "hydration", "flask", "bottle", "belt"])
    };

    // Words that say nothing about which product is wanted ("running" fits almost everything here).
    private static readonly HashSet<string> IgnoredWords =
    [
        "a", "about", "all", "am", "an", "and", "any", "are", "at", "available", "below", "best", "between", "budget", "buy", "can",
        "cheap", "cheaper", "cheapest", "could", "deal", "discount", "do", "does", "find", "for", "from", "gear", "get",
        "give", "good", "great", "have", "hello", "help", "hey", "hi", "how", "i", "ils", "in", "is", "it", "item", "less", "like", "looking",
        "max", "me", "more", "most", "my", "need", "new", "nis", "now", "of", "offer", "on", "one", "or", "out", "over", "please", "price",
        "product", "recommend", "right", "run", "runner", "running", "sale", "sell", "shekel", "shop", "should", "show", "some", "something",
        "stock", "suggest", "tell", "than", "thank", "that", "the", "there", "these", "this", "to", "under", "up", "use",
        "want", "was", "we", "what", "when", "which", "who", "will", "with", "would", "you", "your"
    ];

    public static (string Answer, List<int> ProductIds) Recommend(string question, List<Product> products)
    {
        var text = question.ToLowerInvariant();
        var words = Regex.Matches(text, @"[\p{L}\d]+").Select(m => Singular(m.Value)).Distinct().ToList();

        // ---------- 1. What is the visitor asking for? ----------

        var (minPrice, maxPrice) = FindPriceRange(text);
        var categories = CategoryHints
            .Where(c => c.Value.Keywords.Any(words.Contains))
            .Select(c => c.Key)
            .ToList();
        var wantsSale = Regex.IsMatch(text, @"\b(sales?|discount(s|ed)?|deals?|offers?)\b");
        var wantsCheap = Regex.IsMatch(text, @"\b(cheap(er|est)?|affordable|lowest)\b");
        var asksOutOfStock = Regex.IsMatch(text, @"\b(out of stock|sold out|unavailable)\b");

        var searchWords = words.Where(w => !IgnoredWords.Contains(w)).ToList();
        if (searchWords.Contains("sore"))
        {
            searchWords.AddRange(["massage", "muscle", "ache"]); // what helps sore legs, in catalog words
        }

        // ---------- 2. Filter ----------

        var matches = products
            .Where(p => categories.Count == 0 || categories.Contains(p.Category!.Name))
            .Where(p => !wantsSale || p.HasActiveDiscount)
            .ToList();

        // If product names were mentioned ("garmin 265"), keep only the products that match the most words.
        var bestNameScore = matches.Select(p => CountWords(p.Name, searchWords)).DefaultIfEmpty(0).Max();
        if (bestNameScore > 0)
        {
            matches = matches.Where(p => CountWords(p.Name, searchWords) == bestNameScore).ToList();
        }

        var hasFilter = categories.Count > 0 || wantsSale || wantsCheap || asksOutOfStock
            || minPrice.HasValue || maxPrice.HasValue || bestNameScore > 0;
        if (!hasFilter)
        {
            // Nothing specific recognized: only keep products whose description or specifications match.
            matches = matches.Where(p => TextScore(p, searchWords) > 0).ToList();
            if (matches.Count == 0)
            {
                return ("I can help you find products in our shop. Try a category, a budget or a brand, " +
                        "for example \"running shoes under ₪550\" or \"what's on sale?\"", []);
            }
        }

        // ---------- 3. Sort: best text match first (or cheapest first, if asked) ----------

        matches = wantsCheap
            ? matches.OrderBy(p => p.EffectivePrice).ToList()
            : matches.OrderByDescending(p => TextScore(p, searchWords)).ThenBy(p => p.Id).ToList();

        // ---------- 4. Price and stock, then the answer ----------

        var inBudget = matches
            .Where(p => (minPrice == null || p.EffectivePrice >= minPrice) && (maxPrice == null || p.EffectivePrice <= maxPrice))
            .ToList();
        var description = Describe(categories, wantsSale, minPrice, maxPrice);

        if (asksOutOfStock)
        {
            var soldOut = inBudget.Where(p => p.StockQuantity == 0).ToList();
            return soldOut.Count == 0
                ? ($"None of our {description} are out of stock right now.", [])
                : ($"These {description} are out of stock right now:", TakeIds(soldOut));
        }

        var available = inBudget.Where(p => p.StockQuantity > 0).ToList();
        if (available.Count > 0)
        {
            var count = Math.Min(available.Count, MaxResults);
            var total = available.Count > MaxResults ? $" of {available.Count}" : "";
            return available.Count == 1
                ? ($"I found one match: {available[0].Name}, {available[0].EffectivePrice:C}, {available[0].StockQuantity} in stock.", TakeIds(available))
                : ($"Here are {count}{total} {description} that are in stock:", TakeIds(available));
        }

        // The product exists but is sold out: say so, and offer something similar.
        if (inBudget.Count > 0)
        {
            var soldOut = inBudget[0];
            var alternatives = products
                .Where(p => p.CategoryId == soldOut.CategoryId && p.StockQuantity > 0)
                .Where(p => maxPrice == null || p.EffectivePrice <= maxPrice)
                .OrderBy(p => Math.Abs(p.EffectivePrice - soldOut.EffectivePrice))
                .Take(MaxResults - 1)
                .ToList();
            return ($"{soldOut.Name} is out of stock right now." + (alternatives.Count > 0 ? " These are similar and in stock:" : ""),
                TakeIds(alternatives));
        }

        // Nothing in the price range: offer the closest price.
        var closest = matches
            .Where(p => p.StockQuantity > 0)
            .OrderBy(p => Math.Abs(p.EffectivePrice - (maxPrice ?? minPrice ?? 0)))
            .FirstOrDefault();
        return closest == null
            ? ($"Sorry, we don't have any {description} right now.", [])
            : ($"Sorry, we don't have any {description}. The closest is {closest.Name} for {closest.EffectivePrice:C}.", [closest.Id]);
    }

    // Understands "between 400 and 600", "under ₪550", "over 100" and a plain "₪550" (treated as a maximum).
    // The currency can come before or after the number: ₪550, 550 NIS, 550 ILS, 550 ש"ח.
    // Numbers alone are ignored, because they are often part of a name ("Pegasus 41").
    private static (decimal? Min, decimal? Max) FindPriceRange(string text)
    {
        // The last part rejects numbers that are not prices, such as "under 300 g" or "under 3:30".
        const string currency = @"(?:₪|(?:ils|nis|shekels?)\b|ש[""״'׳]{0,2}ח)";
        const string price = $@"(?:{currency}\s*)?(\d[\d,]*(?:\.\d+)?)(?![\d:]|[.,]\d|\s*(?:g|kg|mm|cm|km|k|h|hours?|minutes?|days?|miles?)\b)(?:\s*{currency})?";

        var between = Regex.Match(text, $@"\bbetween\s+{price}\s+(?:and|to)\s+{price}");
        if (between.Success)
        {
            var first = ToDecimal(between.Groups[1].Value);
            var second = ToDecimal(between.Groups[2].Value);
            return (Min(first, second), Max(first, second));
        }

        var min = Regex.Match(text, $@"\b(?:over|above|more than|at least|from)\s+{price}");
        var max = Regex.Match(text, $@"\b(?:under|below|less than|cheaper than|up to|at most|max|maximum|within|budget(?: of| is)?)\s+{price}");
        if (!max.Success && !min.Success)
        {
            max = Regex.Match(text, $@"(?={currency}|\d[\d,.]*\s*{currency}){price}");
        }

        return (min.Success ? ToDecimal(min.Groups[1].Value) : null, max.Success ? ToDecimal(max.Groups[1].Value) : null);
    }

    // Null if the number is too large to be a price.
    private static decimal? ToDecimal(string number)
    {
        return decimal.TryParse(number, NumberStyles.Number, CultureInfo.InvariantCulture, out var value) ? value : null;
    }

    private static decimal? Min(decimal? a, decimal? b) => a < b ? a : b;

    private static decimal? Max(decimal? a, decimal? b) => a > b ? a : b;

    // "watch" and "watches" or "shoe" and "shoes" should count as the same word.
    private static string Singular(string word)
    {
        return word.Length > 3 && word.EndsWith('s') && !word.EndsWith("ss") && !word.EndsWith("is") ? word[..^1] : word;
    }

    // How many of the words appear in the text, as whole words.
    private static int CountWords(string text, List<string> words)
    {
        return words.Count(w => Regex.IsMatch(text, $@"\b{Regex.Escape(w)}(s|es)?\b", RegexOptions.IgnoreCase));
    }

    private static int TextScore(Product product, List<string> words)
    {
        return 3 * CountWords(product.Name, words)
            + 2 * CountWords(product.Description, words)
            + CountWords(product.Specifications, words);
    }

    private static List<int> TakeIds(List<Product> products)
    {
        return products.Take(MaxResults).Select(p => p.Id).ToList();
    }

    // For example "running shoes on sale under ₪550.00".
    private static string Describe(List<string> categories, bool onSale, decimal? min, decimal? max)
    {
        var result = categories.Count > 0
            ? string.Join(" and ", categories.Select(c => CategoryHints[c].Label))
            : "products";

        if (onSale)
        {
            result += " on sale";
        }

        if (min.HasValue && max.HasValue)
        {
            return $"{result} between {min:C} and {max:C}";
        }

        if (max.HasValue)
        {
            return $"{result} under {max:C}";
        }

        return min.HasValue ? $"{result} over {min:C}" : result;
    }
}
