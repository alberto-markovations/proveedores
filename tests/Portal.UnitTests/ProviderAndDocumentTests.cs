using System.Security.Claims;
using Documents.Api.Domain;
using Markovations.Proveedores.BuildingBlocks.Auth;
using Providers.Api.Endpoints;

namespace Portal.UnitTests;

public class RucValidationTests
{
    [Theory]
    [InlineData("20100047218", true)]   // valid company RUC
    [InlineData("20100047219", false)]  // wrong check digit
    [InlineData("30100047218", false)]  // invalid prefix
    [InlineData("2010004721", false)]   // too short
    [InlineData("2010004721A", false)]  // not numeric
    public void Validates_peruvian_ruc(string ruc, bool expected) =>
        Assert.Equal(expected, ProviderValidation.IsValidRuc(ruc));
}

public class ProviderAccessTests
{
    private static ClaimsPrincipal Principal(string role, Guid? providerId = null)
    {
        var claims = new List<Claim> { new("role", role) };
        if (providerId is { } id) claims.Add(new Claim(PortalClaimTypes.ProviderId, id.ToString()));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "test", "name", "role"));
    }

    [Fact]
    public void Provider_user_only_accesses_own_provider()
    {
        var own = Guid.NewGuid();
        var user = Principal(Roles.ProviderUser, own);
        Assert.True(user.CanAccessProvider(own));
        Assert.False(user.CanAccessProvider(Guid.NewGuid()));
    }

    [Fact]
    public void Super_user_accesses_any_provider() =>
        Assert.True(Principal(Roles.SuperUser).CanAccessProvider(Guid.NewGuid()));
}

public class UploadRulesTests
{
    private static readonly byte[] Pdf = "%PDF-1.7"u8.ToArray();
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    [Fact]
    public void Accepts_pdf_with_pdf_signature()
    {
        var (type, error) = UploadRules.Check("ficha-ruc.pdf", 1000, Pdf);
        Assert.Null(error);
        Assert.Equal("application/pdf", type);
    }

    [Fact]
    public void Rejects_renamed_file() =>
        Assert.Equal("document.contentMismatch", UploadRules.Check("factura.pdf", 1000, Png).Error);

    [Fact]
    public void Rejects_unsupported_extension() =>
        Assert.Equal("document.unsupportedType", UploadRules.Check("script.exe", 1000, Pdf).Error);

    [Fact]
    public void Rejects_oversized_file() =>
        Assert.Equal("document.tooLarge", UploadRules.Check("big.pdf", UploadRules.MaxSizeBytes + 1, Pdf).Error);

    [Fact]
    public void Safe_file_name_strips_path_and_special_characters() =>
        Assert.Equal("Constancia_n__1.pdf", UploadRules.SafeFileName("../../Constancia nº 1.pdf"));
}
