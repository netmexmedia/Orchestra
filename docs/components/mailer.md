# Orchestra.Component.Mailer

Dispatches transactional emails configured via Symfony-style `MAILER_DSN` connection strings (`null://`, `log://`, `smtp://`, `smtps://`).

## Dependencies
- `Orchestra.Contracts.Mailer`

## Basic Usage

```csharp
var mailer = new DsnMailer("smtp://user:pass@example.com");
await mailer.SendAsync(new Email
{
    FromAddress = "noreply@orchestra.dev",
    ToAddresses = ["ada@orchestra.dev"],
    SubjectLine = "Welcome",
    HtmlBody = "<h1>Hello Ada!</h1>"
});
```

## Key Features & Extension Points
* DSN Schemes: Supports `null://` (no-op), `log://` (console/custom logger output), `smtp://`, and `smtps://` with automatic TLS detection on ports `587` and `465`.
* Inspection: Exposes `SentEmails` for verifying dispatched messages in development and tests.

## Exceptions (`IMailerException`)

| Exception                    | When Thrown                                                             |
|------------------------------|-------------------------------------------------------------------------|
| `UnsupportedSchemeException` | The configured `MAILER_DSN` uses an unrecognized scheme or invalid URI. |
| `TransportException`         | An SMTP transport error occurs while sending an email.                  |
