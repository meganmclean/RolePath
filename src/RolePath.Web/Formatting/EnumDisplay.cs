using System.Text.RegularExpressions;

namespace RolePath.Web.Formatting;

public static partial class EnumDisplay
{
    /// <summary>
    /// Inserts spaces between words.
    /// </summary>
    public static string Humanise(object? value) =>
        value is null ? string.Empty : WordBoundary().Replace(value.ToString()!, " ");

    [GeneratedRegex("(?<=[a-z])(?=[A-Z])")]
    private static partial Regex WordBoundary();
}