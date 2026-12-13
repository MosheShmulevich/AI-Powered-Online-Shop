namespace AIPoweredOnlineShop.Models;

public sealed record AssistantProduct(int Id, string Name, string Category, string Specifications,
    decimal Price, decimal? OriginalPrice, string ImageUrl);

public sealed record AssistantResponse(string Message, AssistantProduct[] Products, bool Comparison = false);
