using System.Security.Cryptography;
using System.Text;
using LinaKids.Api.Services;
using Xunit;

namespace LinaKids.Api.Tests;

public sealed class MetaWebhookSignatureValidatorTests
{
    [Fact]
    public void AcceptsValidSha256Signature()
    {
        var body = Encoding.UTF8.GetBytes("{\"object\":\"whatsapp_business_account\"}");
        const string secret = "test-app-secret";
        var signature = "sha256=" + Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), body)).ToLowerInvariant();

        Assert.True(MetaWebhookSignatureValidator.IsValid(body, signature, secret));
    }

    [Fact]
    public void RejectsModifiedPayload()
    {
        var body = Encoding.UTF8.GetBytes("{\"status\":\"sent\"}");
        const string secret = "test-app-secret";
        var signature = "sha256=" + Convert.ToHexString(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), body)).ToLowerInvariant();

        Assert.False(MetaWebhookSignatureValidator.IsValid(Encoding.UTF8.GetBytes("{\"status\":\"delivered\"}"), signature, secret));
    }

    [Theory]
    [InlineData(null, "secret")]
    [InlineData("sha256=invalid", "secret")]
    [InlineData("not-a-signature", "secret")]
    [InlineData("sha256=0000", "secret")]
    [InlineData("sha256=0000000000000000000000000000000000000000000000000000000000000000", null)]
    public void RejectsMissingOrMalformedSignature(string? signature, string? secret)
    {
        Assert.False(MetaWebhookSignatureValidator.IsValid("payload"u8, signature, secret));
    }
}
