using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PayLense.Application.Common;
using PayLense.Application.Interfaces;
using PayLense.Domain.Enums;

namespace PayLense.Infrastructure.Services;


public class SmtpOtpSender : IOtpSender
{
    private readonly EmailSettings _email;
    private readonly ILogger<SmtpOtpSender> _logger;

    public SmtpOtpSender(IOptions<EmailSettings> email, ILogger<SmtpOtpSender> logger)
    {
        _email = email.Value;
        _logger = logger;
    }

    public async Task SendEmailAsync(string email, string code, OtpPurpose purpose)
    {
        if (string.IsNullOrWhiteSpace(_email.Host) || string.IsNullOrWhiteSpace(_email.FromEmail))
        {
            _logger.LogError("Email settings are missing (Email:Host / Email:FromEmail). OTP email to {Email} was NOT sent.", email);
            return;
        }

        var subject = purpose switch
        {
            OtpPurpose.EmailConfirmation => "PayLense - Confirm your email",
            OtpPurpose.LoginTwoFactor => "PayLense - Your sign-in code",
            _ => "PayLense - Verification code"
        };

        var body =
            $"<div style=\"font-family:Arial,sans-serif\">" +
            $"<p>Your PayLense verification code is:</p>" +
            $"<h2 style=\"letter-spacing:4px\">{code}</h2>" +
            $"<p>This code expires in 5 minutes. If you didn't request it, you can ignore this email.</p>" +
            $"</div>";

        try
        {
            using var client = new SmtpClient(_email.Host, _email.Port)
            {
                EnableSsl = _email.EnableSsl,
                Credentials = string.IsNullOrWhiteSpace(_email.Username)
                    ? CredentialCache.DefaultNetworkCredentials
                    : new NetworkCredential(_email.Username, _email.Password)
            };

            using var message = new MailMessage
            {
                From = new MailAddress(_email.FromEmail, _email.FromName),
                Subject = subject,
                Body = body,
                IsBodyHtml = true
            };
            message.To.Add(email);

            await client.SendMailAsync(message);
        }
        catch (Exception ex)
        {
            // مش هنوقّع الـ signup/signin عشان الإيميل فشل - اليوزر يقدر يعمل resend-otp
            _logger.LogError(ex, "Failed to send OTP email to {Email}", email);
        }
    }

    public Task SendSmsAsync(string phoneNumber, string code, OtpPurpose purpose)
    {
        _logger.LogWarning("No SMS provider configured. SMS OTP for {Phone} ({Purpose}) was NOT sent.", phoneNumber, purpose);
        return Task.CompletedTask;
    }
}
