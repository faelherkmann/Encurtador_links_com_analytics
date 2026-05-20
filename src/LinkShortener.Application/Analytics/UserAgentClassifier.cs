namespace LinkShortener.Application.Analytics;

public static class UserAgentClassifier
{
    public const string Unknown = "Outro";

    public static string Classify(string? userAgent)
    {
        if (string.IsNullOrWhiteSpace(userAgent)) return Unknown;

        var ua = userAgent;

        if (ua.Contains("Edg/", StringComparison.OrdinalIgnoreCase) ||
            ua.Contains("Edge/", StringComparison.OrdinalIgnoreCase))
            return "Edge";

        if (ua.Contains("OPR/", StringComparison.OrdinalIgnoreCase) ||
            ua.Contains("Opera/", StringComparison.OrdinalIgnoreCase))
            return "Opera";

        if (ua.Contains("Firefox/", StringComparison.OrdinalIgnoreCase))
            return "Firefox";

        if (ua.Contains("Chrome/", StringComparison.OrdinalIgnoreCase))
            return "Chrome";

        if (ua.Contains("Safari/", StringComparison.OrdinalIgnoreCase))
            return "Safari";

        return Unknown;
    }
}
