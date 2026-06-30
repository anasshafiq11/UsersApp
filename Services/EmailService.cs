using Users.API.Helpers;
using Users.API.Services.Interfaces;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Users.API.Services;

public class EmailService : IEmailService
{
    private readonly EmailSettings _emailSettings;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IOptions<EmailSettings> emailOptions, ILogger<EmailService> logger)
    {
        _emailSettings = emailOptions.Value;
        _logger = logger;
    }

    public async Task SendEmailConfirmationAsync(
        string toEmail, string userName, string confirmationLink, CancellationToken ct = default)
    {
        var subject = "Confirm your Users account";
        var body = $@"
            <h2>Welcome to Users, {userName}!</h2>
            <p>Please confirm your email address by clicking the link below:</p>
            <p><a href='{confirmationLink}' style='padding:10px 20px;background:#007bff;color:#fff;text-decoration:none;border-radius:4px;'>
                Confirm Email
            </a></p>
            <p>This link expires in 24 hours.</p>
            <p>If you did not create an account, please ignore this email.</p>";

        await SendAsync(toEmail, subject, body, ct);
    }

    public async Task SendPasswordResetAsync(
        string toEmail, string userName, string resetLink, CancellationToken ct = default)
    {
        var subject = "Reset your Users password";
        
        var body = $@"
            <h2>Password Reset Request</h2>
            <p>Hi {userName},</p>
            <p>Click the button below to reset your password. This link expires in 1 hour.</p>
            <p><a href='{resetLink}' style='padding:10px 20px;background:#dc3545;color:#fff;text-decoration:none;border-radius:4px;'>
                Reset Password
            </a></p>
            <p>If you did not request a password reset, please ignore this email.</p>";

        await SendAsync(toEmail, subject, body, ct);
    }

    public async Task SendWelcomeEmailAsync(string toEmail, string userName, CancellationToken ct = default)
    {
        var subject = "Welcome to Users!";
        
        var body = $@"
            <h2>Your account is now active!</h2>
            <p>Hi {userName}, your email has been confirmed.</p>
            <p>You can now log in and start using the platform.</p>";

        await SendAsync(toEmail, subject, body, ct);
    }


    private async Task SendAsync(string toEmail, string subject, string htmlBody, CancellationToken ct)
    {
        try
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(_emailSettings.SenderName, _emailSettings.SenderEmail));
            message.To.Add(new MailboxAddress(toEmail, toEmail));
            message.Subject = subject;
            message.Body = new BodyBuilder { HtmlBody = htmlBody }.ToMessageBody();

            using var smtp = new SmtpClient();
            await smtp.ConnectAsync(
                _emailSettings.SmtpHost,
                _emailSettings.SmtpPort,
                _emailSettings.EnableSsl ? SecureSocketOptions.StartTls : SecureSocketOptions.None,
                ct);

            await smtp.AuthenticateAsync(_emailSettings.Username, _emailSettings.Password, ct);
            
            await smtp.SendAsync(message, ct);
            
            await smtp.DisconnectAsync(true, ct);

            _logger.LogInformation("Email sent to {Email} with subject '{Subject}'", toEmail, subject);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email to {Email}", toEmail);
        }
    }
}
