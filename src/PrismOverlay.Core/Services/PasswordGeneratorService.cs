using System.Security.Cryptography;
using System.Text;

namespace PrismOverlay.Core.Services;

/// <summary>
/// Cryptographically secure local password and passphrase generator.
/// </summary>
public static class PasswordGeneratorService
{
    private const string Lower = "abcdefghijklmnopqrstuvwxyz";
    private const string Upper = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
    private const string Digits = "0123456789";
    private const string Symbols = "!@#$%^&*()-_=+[]{}|;:,.<>?";

    private static readonly string[] WordList =
    [
        "aurora", "beacon", "cascade", "delta", "eclipse", "falcon", "glacier", "horizon",
        "indigo", "jasper", "krypton", "lantern", "meadow", "nebula", "obsidian", "prism",
        "quartz", "ripple", "solstice", "timber", "umbra", "vertex", "willow", "zenith"
    ];

    public static string GeneratePassword(
        int length = 16,
        bool includeUpper = true,
        bool includeLower = true,
        bool includeDigits = true,
        bool includeSymbols = true,
        string excludedChars = "")
    {
        length = Math.Clamp(length, 6, 128);
        var pool = new StringBuilder();
        if (includeLower) pool.Append(Lower);
        if (includeUpper) pool.Append(Upper);
        if (includeDigits) pool.Append(Digits);
        if (includeSymbols) pool.Append(Symbols);

        string allowed = new(pool.ToString().Where(c => !excludedChars.Contains(c)).ToArray());
        if (string.IsNullOrEmpty(allowed)) allowed = Lower + Digits;

        var result = new char[length];
        for (int i = 0; i < length; i++)
        {
            result[i] = allowed[RandomNumberGenerator.GetInt32(allowed.Length)];
        }
        return new string(result);
    }

    public static string GeneratePassphrase(int wordCount = 4, string separator = "-")
    {
        wordCount = Math.Clamp(wordCount, 3, 10);
        var words = new string[wordCount];
        for (int i = 0; i < wordCount; i++)
        {
            words[i] = WordList[RandomNumberGenerator.GetInt32(WordList.Length)];
        }
        return string.Join(separator, words);
    }
}
