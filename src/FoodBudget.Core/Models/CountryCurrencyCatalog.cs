namespace FoodBudget.Core.Models;

public sealed record CountryOption(string Code, string DefaultCurrency, string NameKey);
public sealed record CurrencyOption(string Code, string NameKey);

/// <summary>
/// Single reference catalog of supported countries and currencies.
/// </summary>
public static class CountryCurrencyCatalog
{
    public static IReadOnlyList<CountryOption> Countries { get; } =
    [
        new("PL", "PLN", "Country_PL"),
        new("UA", "UAH", "Country_UA"),
        new("DE", "EUR", "Country_DE"),
        new("CZ", "CZK", "Country_CZ"),
        new("SK", "EUR", "Country_SK"),
        new("LT", "EUR", "Country_LT"),
        new("LV", "EUR", "Country_LV"),
        new("EE", "EUR", "Country_EE"),
        new("GB", "GBP", "Country_GB"),
        new("US", "USD", "Country_US")
    ];

    public static IReadOnlyList<CurrencyOption> Currencies { get; } =
    [
        new("PLN", "Currency_PLN"),
        new("UAH", "Currency_UAH"),
        new("EUR", "Currency_EUR"),
        new("CZK", "Currency_CZK"),
        new("GBP", "Currency_GBP"),
        new("USD", "Currency_USD")
    ];

    public static string GetDefaultCurrency(string? countryCode)
    {
        if (string.IsNullOrWhiteSpace(countryCode))
        {
            return "PLN";
        }

        var match = Countries.FirstOrDefault(c => string.Equals(c.Code, countryCode.Trim(), StringComparison.OrdinalIgnoreCase));
        return match?.DefaultCurrency ?? "PLN";
    }
}
