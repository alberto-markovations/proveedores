using System.Net.Mail;
using Providers.Api.Domain;

namespace Providers.Api.Endpoints;

public sealed record ProviderDto(
    Guid Id, string LegalName, string? TradeName, string TaxId, string Country, string? Category,
    string? Address, string? City, string ContactName, string ContactEmail, string? ContactPhone, string? Website,
    string? BankName, string? BankAccountNumber, string? BankInterbankCode, string? BankAccountCurrency,
    ProviderStatus Status, string? InternalNotes, DateTimeOffset CreatedUtc, DateTimeOffset UpdatedUtc)
{
    /// <summary>Internal notes are only included for Markovations super users.</summary>
    public static ProviderDto From(Provider p, bool includeInternal) => new(
        p.Id, p.LegalName, p.TradeName, p.TaxId, p.Country, p.Category,
        p.Address, p.City, p.ContactName, p.ContactEmail, p.ContactPhone, p.Website,
        p.BankName, p.BankAccountNumber, p.BankInterbankCode, p.BankAccountCurrency,
        p.Status, includeInternal ? p.InternalNotes : null, p.CreatedUtc, p.UpdatedUtc);
}

public sealed record ProviderSummaryDto(Guid Id, string LegalName, string? TradeName, string TaxId, string Country, ProviderStatus Status, DateTimeOffset CreatedUtc);

/// <summary>Super user: create a provider company.</summary>
public sealed record CreateProviderRequest(
    string LegalName, string? TradeName, string TaxId, string? Country, string? Category,
    string ContactName, string ContactEmail, string? ContactPhone, string? InternalNotes);

/// <summary>Super user: edit identity fields and internal notes.</summary>
public sealed record AdminUpdateProviderRequest(
    string LegalName, string? TradeName, string TaxId, string? Country, string? Category, string? InternalNotes);

public sealed record ChangeStatusRequest(ProviderStatus Status);

/// <summary>Provider user: edit own contact, address and payment details.</summary>
public sealed record UpdateProfileRequest(
    string? TradeName, string? Address, string? City, string ContactName, string ContactEmail, string? ContactPhone,
    string? Website, string? BankName, string? BankAccountNumber, string? BankInterbankCode, string? BankAccountCurrency);

internal static class ProviderValidation
{
    public static Dictionary<string, string[]> Validate(CreateProviderRequest r)
    {
        var errors = ValidateIdentity(r.LegalName, r.TaxId, r.Country);
        ValidateContact(errors, r.ContactName, r.ContactEmail);
        return errors;
    }

    public static Dictionary<string, string[]> Validate(AdminUpdateProviderRequest r) =>
        ValidateIdentity(r.LegalName, r.TaxId, r.Country);

    public static Dictionary<string, string[]> Validate(UpdateProfileRequest r)
    {
        var errors = new Dictionary<string, string[]>();
        ValidateContact(errors, r.ContactName, r.ContactEmail);
        if (r.BankAccountCurrency is { Length: > 0 } c && (c.Length != 3 || !c.All(char.IsLetter)))
            errors["bankAccountCurrency"] = ["validation.currency"];
        if (r.Website is { Length: > 0 } w && !Uri.TryCreate(w, UriKind.Absolute, out _))
            errors["website"] = ["validation.url"];
        return errors;
    }

    private static Dictionary<string, string[]> ValidateIdentity(string legalName, string taxId, string? country)
    {
        var errors = new Dictionary<string, string[]>();
        if (string.IsNullOrWhiteSpace(legalName)) errors["legalName"] = ["validation.required"];
        if (string.IsNullOrWhiteSpace(taxId)) errors["taxId"] = ["validation.required"];
        else if (NormalizeCountry(country) == "PE" && !IsValidRuc(taxId.Trim())) errors["taxId"] = ["validation.ruc"];
        if (country is { Length: > 0 } && (country.Trim().Length != 2 || !country.Trim().All(char.IsLetter)))
            errors["country"] = ["validation.country"];
        return errors;
    }

    private static void ValidateContact(Dictionary<string, string[]> errors, string contactName, string contactEmail)
    {
        if (string.IsNullOrWhiteSpace(contactName)) errors["contactName"] = ["validation.required"];
        if (string.IsNullOrWhiteSpace(contactEmail) || !MailAddress.TryCreate(contactEmail.Trim(), out _))
            errors["contactEmail"] = ["validation.email"];
    }

    public static string NormalizeCountry(string? country) =>
        string.IsNullOrWhiteSpace(country) ? "PE" : country.Trim().ToUpperInvariant();

    /// <summary>Peruvian RUC: 11 digits, valid prefix and modulo-11 check digit.</summary>
    public static bool IsValidRuc(string ruc)
    {
        if (ruc.Length != 11 || !ruc.All(char.IsAsciiDigit)) return false;
        if (ruc[..2] is not ("10" or "15" or "16" or "17" or "20")) return false;

        int[] weights = [5, 4, 3, 2, 7, 6, 5, 4, 3, 2];
        var sum = 0;
        for (var i = 0; i < 10; i++) sum += (ruc[i] - '0') * weights[i];
        var check = 11 - (sum % 11);
        if (check == 10) check = 0;
        else if (check == 11) check = 1;
        return check == ruc[10] - '0';
    }

    public static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
