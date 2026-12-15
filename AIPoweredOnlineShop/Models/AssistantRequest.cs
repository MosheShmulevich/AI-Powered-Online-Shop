using System.ComponentModel.DataAnnotations;

namespace AIPoweredOnlineShop.Models;

public sealed class AssistantRequest
{
    public string? QuickAction { get; init; }

    [Required, StringLength(500)]
    public string Question { get; init; } = "";

    [Required, MaxLength(3)]
    public int[] PreviousIds { get; init; } = [];

    [Required, MaxLength(3)]
    public string[] History { get; init; } = [];
}
