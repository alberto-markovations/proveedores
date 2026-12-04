using System.Security.Cryptography;

namespace Identity.Api.Services;

public static class PasswordPolicy
{
    public const int MinLength = 10;

    /// <summary>Returns error codes (translated by the frontend); empty when the password is valid.</summary>
    public static IReadOnlyList<string> Validate(string? password)
    {
        var errors = new List<string>();
        if (string.IsNullOrEmpty(password) || password.Length < MinLength) errors.Add("password.tooShort");
        if (password is null || !password.Any(char.IsUpper)) errors.Add("password.needsUpper");
        if (password is null || !password.Any(char.IsLower)) errors.Add("password.needsLower");
        if (password is null || !password.Any(char.IsDigit)) errors.Add("password.needsDigit");
        return errors;
    }

    /// <summary>Temporary password handed to the super user once; the provider must change it at first login.</summary>
    public static string GenerateTemporary(int length = 14)
    {
        const string upper = "ABCDEFGHJKLMNPQRSTUVWXYZ";
        const string lower = "abcdefghijkmnopqrstuvwxyz";
        const string digits = "23456789";
        const string symbols = "!@#$%*?";
        const string all = upper + lower + digits + symbols;

        var chars = new char[length];
        chars[0] = upper[RandomNumberGenerator.GetInt32(upper.Length)];
        chars[1] = lower[RandomNumberGenerator.GetInt32(lower.Length)];
        chars[2] = digits[RandomNumberGenerator.GetInt32(digits.Length)];
        chars[3] = symbols[RandomNumberGenerator.GetInt32(symbols.Length)];
        for (var i = 4; i < length; i++)
        {
            chars[i] = all[RandomNumberGenerator.GetInt32(all.Length)];
        }
        RandomNumberGenerator.Shuffle(chars.AsSpan());
        return new string(chars);
    }
}
