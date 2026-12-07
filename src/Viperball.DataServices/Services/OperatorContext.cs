using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;

namespace Viperball.DataServices.Services;

public sealed class OperatorContext(AuthenticationStateProvider authenticationStateProvider, IConfiguration configuration)
{
    public async Task<Operator> GetAsync()
    {
        if (!configuration.GetValue<bool>("AzureAd:Enabled"))
        {
            return Operator.LocalAdmin;
        }

        var state = await authenticationStateProvider.GetAuthenticationStateAsync();
        return FromClaims(state.User, configuration.GetValue<bool>("AzureAd:Enabled"));
    }

    public static Operator FromClaims(ClaimsPrincipal user, bool entraEnabled)
    {
        if (!entraEnabled)
        {
            return Operator.LocalAdmin;
        }

        var name = user.Identity?.Name ?? user.FindFirstValue("preferred_username") ?? "unknown";
        var roles = user.Claims.Where(x => x.Type == ClaimTypes.Role || x.Type == "roles").Select(x => x.Value).ToArray();
        return new Operator(name, roles);
    }
}
