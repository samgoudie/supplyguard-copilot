using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace SupplyGuard.Api.Infrastructure;

public sealed class ReplayAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var identity = new ClaimsIdentity(new[]
        {
            new Claim("oid", "cdc201d6-d8e1-4293-8048-3ffd1462131c"),
            new Claim("tid", "b1687307-eff6-4c06-98a5-b11dd5b1c503"),
            new Claim(ClaimTypes.Name, "SupplyGuard Local User"),
            new Claim(ClaimTypes.Email, "local@supplyguard.local")
        }, Scheme.Name);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme.Name)));
    }
}
