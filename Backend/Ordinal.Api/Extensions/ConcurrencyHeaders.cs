using System.Globalization;
using Ordinal.Api.Exceptions;

namespace Ordinal.Api.Extensions;

public static class ConcurrencyHeaders
{
    // Parses the If-Match header into the version the caller expects to modify.
    // Returns null for "*", which explicitly matches any version.
    public static uint? ParseIfMatch(this string? header)
    {
        if (string.IsNullOrWhiteSpace(header))
            throw new PreconditionRequiredException("If-Match header is required");

        var value = header.Trim();

        if (value == "*")
            return null;

        if (value.StartsWith("W/", StringComparison.Ordinal))
            value = value[2..];

        value = value.Trim('"');

        if (!uint.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var version))
            throw new BadRequestException("If-Match must contain a single ETag returned by this API");

        return version;
    }

    public static string ToETag(this uint version) => $"\"{version}\"";
}
