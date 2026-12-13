using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace AIPoweredOnlineShop.Models;

public class DiscountViewModel : IValidatableObject
{
    [BindNever]
    public string ProductName { get; set; } = string.Empty;

    [Required, Range(1, 99), Display(Name = "Discount (%)")]
    public decimal? Percentage { get; set; }

    [Required, DataType(DataType.Date), Display(Name = "Start date")]
    public DateOnly? Start { get; set; }

    [Required, DataType(DataType.Date), Display(Name = "End date")]
    public DateOnly? End { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Percentage is decimal percent && decimal.Round(percent, 2) != percent)
            yield return new("Use at most two decimal places.", [nameof(Percentage)]);

        if (Start is DateOnly start && End is DateOnly end &&
            end.DayNumber - start.DayNumber is < 0 or > 6)
            yield return new("Choose one to seven days, including both dates.", [nameof(End)]);
    }
}
