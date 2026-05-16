using System.Globalization;

namespace Zytonaa.Api.Services;

public static class Localization
{
    public static string Pick(string? ar, string? en, string? requestedLanguage)
    {
        var lang = Normalize(requestedLanguage);
        if (lang == "en" && !string.IsNullOrWhiteSpace(en))
        {
            return en;
        }

        return ar ?? en ?? string.Empty;
    }

    public static string Normalize(string? requestedLanguage)
    {
        if (string.IsNullOrWhiteSpace(requestedLanguage))
        {
            return "ar";
        }

        var first = requestedLanguage.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        if (string.IsNullOrWhiteSpace(first))
        {
            return "ar";
        }

        try
        {
            var culture = CultureInfo.GetCultureInfo(first);
            return culture.TwoLetterISOLanguageName.Equals("en", StringComparison.OrdinalIgnoreCase) ? "en" : "ar";
        }
        catch (CultureNotFoundException)
        {
            return first.StartsWith("en", StringComparison.OrdinalIgnoreCase) ? "en" : "ar";
        }
    }

    public static string? CleanText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return value;
        }

        return value
            .Replace("<script", "&lt;script", StringComparison.OrdinalIgnoreCase)
            .Replace("</script", "&lt;/script", StringComparison.OrdinalIgnoreCase)
            .Trim();
    }
}
