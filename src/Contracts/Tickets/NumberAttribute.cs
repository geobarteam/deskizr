using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Deskizr.Contracts.Tickets;

/// <summary>
/// A number as the form checks it before it posts and the API again: digits with an optional minus and decimals after the decimal separator
/// of the user's language, no thousands separator; nothing typed is no error (DEV-54). The original's form checks with jQuery Validation's
/// <c>number</c> rule over <c>Globalize.parseFloat</c> (<c>_Layout.cshtml:156-159</c>), which lets thousands separators through.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class NumberAttribute : ValidationAttribute
{
    public NumberAttribute()
        : base("The field {0} must be a number.")
    {
    }

    public override bool IsValid(object? value) => value is not string text || Regex.IsMatch(text, Pattern(CultureInfo.CurrentCulture));

    private static string Pattern(CultureInfo culture) => $@"^(?:-?\d+)?(?:{Regex.Escape(culture.NumberFormat.NumberDecimalSeparator)}\d+)?$";
}
