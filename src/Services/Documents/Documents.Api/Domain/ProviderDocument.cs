namespace Documents.Api.Domain;

public enum DocumentType
{
    /// <summary>Tax registration record (Ficha RUC in Peru).</summary>
    TaxRegistration,
    BankCertificate,
    LegalRepresentativeId,
    PowerOfAttorney,
    InsurancePolicy,
    Contract,
    Other,
}

public enum DocumentStatus
{
    PendingReview,
    Approved,
    Rejected,
}

public sealed class ProviderDocument
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProviderId { get; set; }
    public DocumentType DocumentType { get; set; }

    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long SizeBytes { get; set; }

    /// <summary>Blob path: {providerId}/{documentId}/{safe file name}.</summary>
    public string BlobName { get; set; } = string.Empty;

    public DateOnly? ExpiresOn { get; set; }

    public DocumentStatus Status { get; set; } = DocumentStatus.PendingReview;
    public string? ReviewComment { get; set; }
    public Guid? ReviewedBy { get; set; }
    public DateTimeOffset? ReviewedUtc { get; set; }

    public Guid UploadedBy { get; set; }
    public DateTimeOffset UploadedUtc { get; set; } = DateTimeOffset.UtcNow;
}
