using System.Security.Claims;

namespace Markovations.Proveedores.BuildingBlocks.Auth;

public static class Roles
{
    /// <summary>Markovations staff: creates providers and their accounts, manages statuses.</summary>
    public const string SuperUser = "SuperUser";

    /// <summary>A user that belongs to one provider company.</summary>
    public const string ProviderUser = "ProviderUser";

    public static readonly string[] All = [SuperUser, ProviderUser];
}

public static class PortalClaimTypes
{
    public const string ProviderId = "provider_id";
    public const string MustChangePassword = "must_change_password";
    public const string Language = "lang";
}

public static class Policies
{
    public const string SuperUser = "SuperUser";
    public const string PortalUser = "PortalUser";
}

public static class ClaimsPrincipalExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal user)
    {
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");
        return Guid.TryParse(value, out var id) ? id : Guid.Empty;
    }

    public static Guid? GetProviderId(this ClaimsPrincipal user)
    {
        var value = user.FindFirstValue(PortalClaimTypes.ProviderId);
        return Guid.TryParse(value, out var id) ? id : null;
    }

    public static bool IsSuperUser(this ClaimsPrincipal user) => user.IsInRole(Roles.SuperUser);

    /// <summary>Super users can access every provider; provider users only their own.</summary>
    public static bool CanAccessProvider(this ClaimsPrincipal user, Guid providerId) =>
        user.IsSuperUser() || user.GetProviderId() == providerId;
}
