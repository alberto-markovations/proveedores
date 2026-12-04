namespace Markovations.Proveedores.BuildingBlocks.Auth;

/// <summary>
/// JWT settings shared by every service. Identity issues tokens; the other services only validate them.
/// In production the signing key comes from Azure Key Vault / app settings, never from appsettings.json.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "markovations-proveedores";
    public string Audience { get; set; } = "markovations-proveedores-portal";

    /// <summary>Symmetric HS256 key, at least 32 characters.</summary>
    public string SigningKey { get; set; } = string.Empty;

    public int AccessTokenMinutes { get; set; } = 60;
}
