using Orchestra.Component.Mailer;
using Orchestra.Component.Mailer.Exception;
using Orchestra.Contracts.Mailer;
using Xunit;

namespace Orchestra.Tests.Component.Mailer;

public class MailerTests
{
    private static Email CreateSampleEmail() => new Email()
        .From("noreply@orchestra.dev")
        .To("ada@orchestra.dev")
        .Subject("Welcome")
        .Text("Hello Ada!");

    [Fact]
    public async Task SendAsync_NullDsn_RecordsEmailSilently()
    {
        var mailer = new DsnMailer("null://null");
        var email = CreateSampleEmail();

        await mailer.SendAsync(email);

        Assert.Single(mailer.SentEmails);
        Assert.Same(email, mailer.SentEmails[0]);
    }

    [Fact]
    public async Task SendAsync_LogDsn_LogsMessageAndRecordsEmail()
    {
        var logs = new List<string>();
        var mailer = new DsnMailer("log://default", logs.Add);
        var email = CreateSampleEmail();

        await mailer.SendAsync(email);

        Assert.Single(logs);
        Assert.Contains("ada@orchestra.dev", logs[0]);
        Assert.Contains("Welcome", logs[0]);
        Assert.Single(mailer.SentEmails);
    }

    [Fact]
    public async Task SendAsync_UnsupportedScheme_ThrowsUnsupportedSchemeException()
    {
        var mailer = new DsnMailer("ftp://localhost");
        var ex = await Assert.ThrowsAsync<UnsupportedSchemeException>(() => mailer.SendAsync(CreateSampleEmail()));
        Assert.IsAssignableFrom<IMailerException>(ex);
        Assert.Equal("ftp://localhost", ex.Dsn);
    }
}