using Identity.Api.Domain;
using Identity.Api.Services;
using Markovations.Proveedores.BuildingBlocks.Auth;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Portal.UnitTests;

public class PasswordPolicyTests
{
    [Theory]
    [InlineData("short1A", "password.tooShort")]
    [InlineData("alllowercase123", "password.needsUpper")]
    [InlineData("ALLUPPERCASE123", "password.needsLower")]
    [InlineData("NoDigitsHereAtAll", "password.needsDigit")]
    public void Rejects_weak_passwords(string password, string expectedError) =>
        Assert.Contains(expectedError, PasswordPolicy.Validate(password));

    [Fact]
    public void Accepts_strong_password() => Assert.Empty(PasswordPolicy.Validate("Proveedor2026ok"));

    [Fact]
    public void Generated_temporary_passwords_satisfy_the_policy()
    {
        for (var i = 0; i < 200; i++)
        {
            Assert.Empty(PasswordPolicy.Validate(PasswordPolicy.GenerateTemporary()));
        }
    }
}

public class LockoutTests
{
    [Fact]
    public void Locks_after_max_failed_attempts_and_clears_on_success()
    {
        var now = DateTimeOffset.UtcNow;
        var user = new User();

        for (var i = 0; i < User.MaxFailedAttempts - 1; i++) user.RegisterFailedLogin(now);
        Assert.False(user.IsLockedOut(now));

        user.RegisterFailedLogin(now);
        Assert.True(user.IsLockedOut(now));
        Assert.False(user.IsLockedOut(now.Add(User.LockoutDuration).AddSeconds(1)));

        user.RegisterSuccessfulLogin(now);
        Assert.False(user.IsLockedOut(now));
        Assert.Equal(0, user.FailedLoginCount);
    }
}

public class TokenServiceTests
{
    [Fact]
    public void Token_carries_role_and_provider_claims()
    {
        var options = Options.Create(new JwtOptions { SigningKey = new string('k', 40), AccessTokenMinutes = 30 });
        var service = new TokenService(options, TimeProvider.System);
        var providerId = Guid.NewGuid();
        var user = new User
        {
            Email = "ana@proveedor.pe",
            FullName = "Ana Pérez",
            Role = Roles.ProviderUser,
            ProviderId = providerId,
            PreferredLanguage = "es",
            MustChangePassword = true,
        };

        var token = service.CreateToken(user);
        var jwt = new JsonWebToken(token.Token);

        Assert.Equal(user.Id.ToString(), jwt.Subject);
        Assert.Equal(Roles.ProviderUser, jwt.GetClaim("role").Value);
        Assert.Equal(providerId.ToString(), jwt.GetClaim(PortalClaimTypes.ProviderId).Value);
        Assert.Equal("true", jwt.GetClaim(PortalClaimTypes.MustChangePassword).Value);
        Assert.Equal("markovations-proveedores", jwt.Issuer);
    }
}
