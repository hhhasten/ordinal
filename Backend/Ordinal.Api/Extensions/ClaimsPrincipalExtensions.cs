using System.Security.Claims;
using Ordinal.Api.Exceptions;

namespace Ordinal.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static int GetId(this ClaimsPrincipal user)
    {
        var userIdString = user.FindFirstValue(ClaimTypes.NameIdentifier);

        bool isValid = int.TryParse(userIdString, out var result);

        return isValid ? result : throw new UnauthorizedException("User ID is missing in token");
    }
}
