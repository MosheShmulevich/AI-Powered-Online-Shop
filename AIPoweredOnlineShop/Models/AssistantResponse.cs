namespace AIPoweredOnlineShop.Models;

public sealed record AssistantProduct(int Id, string Name, string Category, string Specifications,
    decimal Price, decimal? OriginalPrice, string ImageUrl, string Reason,
    IReadOnlyDictionary<string, string> Attributes, int StockQuantity);

public sealed record AssistantResponse(string Message, AssistantProduct[] Products, bool Comparison = false,
    bool ContinueContext = false);
