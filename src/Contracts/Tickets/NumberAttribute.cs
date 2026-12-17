using System.ComponentModel.DataAnnotations;

namespace Deskizr.Contracts.Tickets;

/// <summary>
/// A number as the original's form checks it before it posts (jQuery Validation's <c>number</c> rule, which MVC's unobtrusive validation
/// puts on a decimal field): digits with an optional minus, thousands by commas and decimals after a dot; nothing typed is no error.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed partial class NumberAttribute : ValidationAttribute
{
    public NumberAttribute()
        : base("The field {0} must be a number.")
    {
    }

    public override bool IsValid(object? value) => value is not string text || text.Length == 0 || NumberPattern().IsMatch(text);

    [System.Text.RegularExpressions.GeneratedRegex(@"^(?:-?\d+|-?\d{1,3}(?:,\d{3})+)?(?:\.\d+)?$")]
    private static partial System.Text.RegularExpressions.Regex NumberPattern();
}
