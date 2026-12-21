using System.Text.RegularExpressions;

namespace Auctions.Domain.ValueObjects;

public static partial class VinValidator
{
    [GeneratedRegex("^[A-HJ-NPR-Z0-9]{17}$", RegexOptions.Compiled)]
    private static partial Regex Iso3779Regex();

    public static string? Normalize(string? vin)
    {
        if (string.IsNullOrWhiteSpace(vin))
        {
            return null;
        }

        return vin.Trim().ToUpperInvariant();
    }

    public static bool IsValid(string? vin)
    {
        if (string.IsNullOrWhiteSpace(vin))
        {
            return true; // VIN is optional
        }

        var normalized = Normalize(vin);
        return normalized is not null && Iso3779Regex().IsMatch(normalized);
    }
}
