using System.Text.RegularExpressions;

namespace FCG.Api.Domain;

public static partial class EmailPolicy
{
    public const int MaxLength = 254;

    public static string Normalize(string email) => email.Trim().ToLowerInvariant();

    public static bool IsValid(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return false;
        }

        var normalized = Normalize(email);
        return normalized.Length <= MaxLength && EmailRegex().IsMatch(normalized);
    }

    [GeneratedRegex(@"^[a-z0-9._%+\-]+@[a-z0-9\-]+(\.[a-z0-9\-]+)*\.[a-z]{2,}$", RegexOptions.CultureInvariant)]
    private static partial Regex EmailRegex();
}
