using System.Globalization;
using System.Net.Http.Headers;
using System.Text.RegularExpressions;

namespace SumUp;

/// <summary>Dates and links advertised by an API operation. Missing fields are null.</summary>
public sealed record DeprecationNotice(
    string OperationId,
    DateTimeOffset? DeprecatedAt,
    DateTimeOffset? SunsetAt,
    string? SuccessorVersion,
    string? Documentation)
{
    private static readonly Regex Link = new(@"<([^<>\s]+)>\s*;\s*rel=""(successor-version|deprecation)""");

    internal static DeprecationNotice? Parse(string operationId, HttpResponseHeaders headers)
    {
        DateTimeOffset? deprecatedAt = null;
        if (headers.TryGetValues("Deprecation", out var dates) &&
            dates.FirstOrDefault() is { } date && date.StartsWith('@') &&
            long.TryParse(date.AsSpan(1), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var seconds) &&
            seconds >= DateTimeOffset.MinValue.ToUnixTimeSeconds() && seconds <= DateTimeOffset.MaxValue.ToUnixTimeSeconds())
        {
            deprecatedAt = DateTimeOffset.FromUnixTimeSeconds(seconds);
        }

        DateTimeOffset? sunsetAt = null;
        if (headers.TryGetValues("Sunset", out var sunsets) &&
            DateTimeOffset.TryParseExact(sunsets.FirstOrDefault(), "r", CultureInfo.InvariantCulture, DateTimeStyles.None, out var sunset))
        {
            sunsetAt = sunset;
        }
        if (deprecatedAt is null && sunsetAt is null)
        {
            return null;
        }

        string? successor = null;
        string? documentation = null;
        if (headers.TryGetValues("Link", out var links))
        {
            foreach (var link in links)
            {
                foreach (Match match in Link.Matches(link))
                {
                    if (match.Groups[2].Value == "deprecation")
                    {
                        documentation = match.Groups[1].Value;
                    }
                    else
                    {
                        successor = match.Groups[1].Value;
                    }
                }
            }
        }
        return new DeprecationNotice(operationId, deprecatedAt, sunsetAt, successor, documentation);
    }
}
