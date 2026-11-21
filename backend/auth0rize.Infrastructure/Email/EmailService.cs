using System.Text;
using System.Text.Json;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Logging;
using MimeKit;

namespace Auth0rize.Infrastructure.Email;

public sealed class EmailService(
    IEmailConfigService emailConfigService,
    IHttpClientFactory httpClientFactory,
    ILogger<EmailService> logger) : IEmailService
{
    private const string BrevoApiUrl = "https://api.brevo.com/v3/smtp/email";

    public async Task SendAsync(string to, string subject, string htmlBody, CancellationToken cancellationToken = default)
    {
        await SendAsync(to, subject, htmlBody, null, cancellationToken);
    }

    public async Task SendAsync(string to, string subject, string htmlBody, string? fromAddress, CancellationToken cancellationToken = default)
    {
        var settings = emailConfigService.GetEffectiveSettings()
            ?? throw new InvalidOperationException("El servicio de correo no está configurado.");

        if (string.Equals(settings.Provider, "brevo", StringComparison.OrdinalIgnoreCase))
        {
            await SendViaBrevoAsync(settings, to, subject, htmlBody, fromAddress, cancellationToken);
            return;
        }

        await SendViaSmtpAsync(settings, to, subject, htmlBody, fromAddress, cancellationToken);
    }

    private static async Task SendViaSmtpAsync(EmailSettings settings, string to, string subject, string htmlBody, string? fromAddress, CancellationToken cancellationToken)
    {
        var message = new MimeMessage();
        message.From.Add(new MailboxAddress(settings.FromName, fromAddress ?? settings.FromAddress));
        message.To.Add(new MailboxAddress(string.Empty, to));
        message.Subject = subject;

        var bodyBuilder = new BodyBuilder { HtmlBody = htmlBody };
        message.Body = bodyBuilder.ToMessageBody();

        var socket = settings.Port == 465
            ? SecureSocketOptions.SslOnConnect
            : settings.UseSsl
                ? SecureSocketOptions.StartTls
                : SecureSocketOptions.None;

        using var client = new SmtpClient { Timeout = 15000 };
        await client.ConnectAsync(settings.Host, settings.Port, socket, cancellationToken);
        await client.AuthenticateAsync(settings.Username, settings.Password, cancellationToken);
        await client.SendAsync(message, cancellationToken);
        await client.DisconnectAsync(true, cancellationToken);
    }

    private async Task SendViaBrevoAsync(EmailSettings settings, string to, string subject, string htmlBody, string? fromAddress, CancellationToken cancellationToken)
    {
        var client = httpClientFactory.CreateClient("brevo");
        client.Timeout = TimeSpan.FromSeconds(15);
        client.DefaultRequestHeaders.Add("api-key", settings.ApiKey);
        client.DefaultRequestHeaders.Add("accept", "application/json");

        var payload = new
        {
            sender = new { name = settings.FromName, email = fromAddress ?? settings.FromAddress },
            to = new[] { new { email = to } },
            subject,
            htmlContent = htmlBody
        };

        var json = JsonSerializer.Serialize(payload, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        using var response = await client.PostAsync(BrevoApiUrl, content, cancellationToken);

        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            logger.LogError("Brevo API error {Status}: {Body}", (int)response.StatusCode, body);
            throw new InvalidOperationException($"Brevo respondió {(int)response.StatusCode}: {body}");
        }

        logger.LogInformation("Brevo accepted mail to {To} from {From}. Response: {Body}",
            to, fromAddress ?? settings.FromAddress, body);
    }
}
