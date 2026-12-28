using System.Security.Cryptography;
using System.Text;

namespace LinaKids.Api.Services;

public static class MetaWebhookSignatureValidator
{
    public static bool IsValid(ReadOnlySpan<byte> body, string? signatureHeader, string? appSecret)
    {
        if (string.IsNullOrWhiteSpace(appSecret) ||
            string.IsNullOrWhiteSpace(signatureHeader) ||
            !signatureHeader.StartsWith("sha256=", StringComparison.Ordinal))
            return false;

        byte[] supplied;
        try
        {
            supplied = Convert.FromHexString(signatureHeader["sha256=".Length..]);
        }
        catch (FormatException)
        {
            return false;
        }

        if (supplied.Length != 32) return false;
        var expected = HMACSHA256.HashData(Encoding.UTF8.GetBytes(appSecret), body);
        return CryptographicOperations.FixedTimeEquals(expected, supplied);
    }
}
