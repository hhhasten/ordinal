using Ordinal.Api.Exceptions;
using Ordinal.Api.Extensions;

namespace Ordinal.Tests;

public class ConcurrencyHeadersTests
{
    [Theory]
    [InlineData("\"17\"", 17u)]
    [InlineData("17", 17u)]
    [InlineData("W/\"17\"", 17u)]
    [InlineData("  \"0\"  ", 0u)]
    public void ParseIfMatch_ReadsVersion(string header, uint expected)
        => Assert.Equal(expected, ConcurrencyHeaders.ParseIfMatch(header));

    [Fact]
    public void ParseIfMatch_Wildcard_ReturnsNull()
        => Assert.Null(ConcurrencyHeaders.ParseIfMatch("*"));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ParseIfMatch_Missing_ThrowsPreconditionRequired(string? header)
        => Assert.Throws<PreconditionRequiredException>(() => ConcurrencyHeaders.ParseIfMatch(header));

    [Theory]
    [InlineData("\"abc\"")]
    [InlineData("1, 2")]
    [InlineData("-1")]
    [InlineData("\"1.5\"")]
    public void ParseIfMatch_Malformed_ThrowsBadRequest(string header)
        => Assert.Throws<BadRequestException>(() => ConcurrencyHeaders.ParseIfMatch(header));

    [Fact]
    public void ToETag_QuotesTheVersion()
        => Assert.Equal("\"42\"", 42u.ToETag());
}
