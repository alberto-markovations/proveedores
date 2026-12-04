namespace Providers.Api.Domain;

public enum ProviderStatus
{
    /// <summary>Created by Markovations; the provider still has to complete its profile and documents.</summary>
    Pending = 0,
    Active = 1,
    Suspended = 2,
    Inactive = 3,
}

public sealed class Provider
{
    public Guid Id { get; set; } = Guid.NewGuid();

    // Company identity (set by Markovations)
    public string LegalName { get; set; } = string.Empty;
    public string? TradeName { get; set; }
    /// <summary>Tax ID, e.g. RUC in Peru.</summary>
    public string TaxId { get; set; } = string.Empty;
    /// <summary>ISO 3166-1 alpha-2.</summary>
    public string Country { get; set; } = "PE";
    public string? Category { get; set; }

    // Contact and address (editable by the provider)
    public string? Address { get; set; }
    public string? City { get; set; }
    public string ContactName { get; set; } = string.Empty;
    public string ContactEmail { get; set; } = string.Empty;
    public string? ContactPhone { get; set; }
    public string? Website { get; set; }

    // Payment details (editable by the provider)
    public string? BankName { get; set; }
    public string? BankAccountNumber { get; set; }
    /// <summary>Interbank code (CCI in Peru).</summary>
    public string? BankInterbankCode { get; set; }
    /// <summary>ISO 4217, e.g. PEN or USD.</summary>
    public string? BankAccountCurrency { get; set; }

    public ProviderStatus Status { get; set; } = ProviderStatus.Pending;

    /// <summary>Internal notes, visible to Markovations only.</summary>
    public string? InternalNotes { get; set; }

    public DateTimeOffset CreatedUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedUtc { get; set; } = DateTimeOffset.UtcNow;
    public Guid? CreatedBy { get; set; }
}
