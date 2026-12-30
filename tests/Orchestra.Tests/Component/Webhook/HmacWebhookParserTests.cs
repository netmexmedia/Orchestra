using System.Security.Authentication;
using System.Security.Cryptography;
using System.Text;
using Orchestra.Component.Webhook;
using Orchestra.Contracts.Security;

namespace Orchestra.Tests.Component.Webhook;

public sealed class HmacWebhookParserTests
{
    [Fact]
    public void HmacWebhookParser_VerifiesValidSignatureAndRejectsTampering()
    {
        const string secret = "super-secret-key";
        const string body = """{"id":"evt_1","type":"payment.succeeded"}""";
        var sig = "sha256=" + Convert.ToHexString(
            HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes(body))).ToLowerInvariant();

        var parser = new HmacWebhookParser("stripe");
        var evt = parser.Parse(body, new Dictionary<string, string> { ["X-Hub-Signature-256"] = sig }, secret);
        Assert.Equal("payment.succeeded", evt.Name);

        Assert.Throws<AuthenticationException>(() =>
            parser.Parse(body, new Dictionary<string, string> { ["X-Hub-Signature-256"] = "sha256=deadbeef" }, secret));
    }
}