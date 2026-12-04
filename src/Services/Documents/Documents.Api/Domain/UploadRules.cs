namespace Documents.Api.Domain;

/// <summary>Allowed uploads: PDF, PNG and JPEG up to 10 MB, checked by extension and file signature.</summary>
public static class UploadRules
{
    public const long MaxSizeBytes = 10 * 1024 * 1024;

    private static readonly Dictionary<string, (string ContentType, byte[][] Signatures)> Allowed = new(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = ("application/pdf", [[0x25, 0x50, 0x44, 0x46]]),
        [".png"] = ("image/png", [[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]]),
        [".jpg"] = ("image/jpeg", [[0xFF, 0xD8, 0xFF]]),
        [".jpeg"] = ("image/jpeg", [[0xFF, 0xD8, 0xFF]]),
    };

    /// <summary>Returns the content type to store, or an error code.</summary>
    public static (string? ContentType, string? Error) Check(string fileName, long length, ReadOnlySpan<byte> header)
    {
        if (length <= 0) return (null, "document.empty");
        if (length > MaxSizeBytes) return (null, "document.tooLarge");

        var ext = Path.GetExtension(fileName);
        if (!Allowed.TryGetValue(ext, out var rule)) return (null, "document.unsupportedType");

        foreach (var signature in rule.Signatures)
        {
            if (header.Length >= signature.Length && header[..signature.Length].SequenceEqual(signature))
            {
                return (rule.ContentType, null);
            }
        }
        return (null, "document.contentMismatch");
    }

    /// <summary>Keeps ASCII letters, digits, dot, dash and underscore; used for the blob path only.</summary>
    public static string SafeFileName(string fileName)
    {
        var name = Path.GetFileName(fileName);
        var safe = new string(name.Select(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_' ? c : '_').ToArray());
        return safe.Length > 120 ? safe[^120..] : safe;
    }
}
