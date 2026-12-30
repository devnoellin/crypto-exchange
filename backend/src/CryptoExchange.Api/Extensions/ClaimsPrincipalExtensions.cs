using System.Security.Claims;
using CryptoExchange.Domain.Common;

namespace CryptoExchange.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static Guid GetAccountId(this ClaimsPrincipal principal)
    {
        string? rawId = principal.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!Guid.TryParse(rawId, out Guid accountId))
        {
            throw new DomainException(ErrorCodes.Unauthorized, "無效的使用者憑證", 401);
        }

        return accountId;
    }
}
