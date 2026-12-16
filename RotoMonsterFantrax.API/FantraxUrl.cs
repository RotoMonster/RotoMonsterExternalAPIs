namespace RotoMonsterFantrax.API;

public static class FantraxUrl
{
    public const string KeyPlaceholder = "{apiKey}";

    public static bool TryBuild(string? url, FantraxOptions options, out Uri? result, out string error)
    {
        result = null;
        error = "";

        if (string.IsNullOrWhiteSpace(url))
        {
            error = "Missing url.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(options.ApiKey))
        {
            error = "The Fantrax API key is not configured.";
            return false;
        }

        var key = Uri.EscapeDataString(options.ApiKey);
        var text = url.Trim().Replace(KeyPlaceholder, key, StringComparison.OrdinalIgnoreCase);

        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri)
            || uri.Scheme != Uri.UriSchemeHttps
            || !options.FantraxHosts.Contains(uri.Host, StringComparer.OrdinalIgnoreCase))
        {
            error = "Only https Fantrax urls are allowed.";
            return false;
        }

        if (!HasApiKey(uri.Query))
        {
            var separator = string.IsNullOrEmpty(uri.Query) ? "?" : "&";
            uri = new Uri(uri.GetLeftPart(UriPartial.Query) + separator + "apiKey=" + key);
        }

        result = uri;
        return true;
    }

    public static string Mask(Uri uri, FantraxOptions options)
    {
        var text = uri.ToString();
        return string.IsNullOrEmpty(options.ApiKey)
            ? text
            : text.Replace(Uri.EscapeDataString(options.ApiKey), "***").Replace(options.ApiKey, "***");
    }

    private static bool HasApiKey(string query)
    {
        return query.TrimStart('?')
            .Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Any(p => p.StartsWith("apiKey=", StringComparison.OrdinalIgnoreCase));
    }
}
