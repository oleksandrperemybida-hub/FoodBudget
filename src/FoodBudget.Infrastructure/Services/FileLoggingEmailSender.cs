using FoodBudget.Core.Interfaces;
using FoodBudget.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace FoodBudget.Infrastructure.Services;

/// <summary>
/// Development email sender that logs outgoing messages and persists them to a local log file.
/// </summary>
public sealed class FileLoggingEmailSender : IEmailSender, Microsoft.AspNetCore.Identity.IEmailSender<ApplicationUser>
{
    private readonly ILogger<FileLoggingEmailSender> _logger;
    private readonly string _logFilePath;
    private static readonly Lock FileLock = new();

    public FileLoggingEmailSender(ILogger<FileLoggingEmailSender> logger, string? logFilePath = null)
    {
        _logger = logger;
        _logFilePath = string.IsNullOrWhiteSpace(logFilePath)
            ? Path.Combine(AppContext.BaseDirectory, "logs", "emails.log")
            : logFilePath;
    }

    public Task SendEmailAsync(string toEmail, string subject, string htmlMessage, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Dev email to {Email} | Subject: {Subject} | Body: {Body}", toEmail, subject, htmlMessage);

        var dir = Path.GetDirectoryName(_logFilePath);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        var entry = $"[{DateTime.UtcNow:O}] TO: {toEmail} | SUBJECT: {subject}{Environment.NewLine}{htmlMessage}{Environment.NewLine}---{Environment.NewLine}";
        lock (FileLock)
        {
            File.AppendAllText(_logFilePath, entry);
        }

        return Task.CompletedTask;
    }

    public Task SendConfirmationLinkAsync(ApplicationUser user, string email, string confirmationLink)
        => SendEmailAsync(email, "Confirm your FoodBudget email", $"Please confirm your account by <a href='{confirmationLink}'>clicking here</a>.");

    public Task SendPasswordResetLinkAsync(ApplicationUser user, string email, string resetLink)
        => SendEmailAsync(email, "Reset your FoodBudget password", $"Please reset your password by <a href='{resetLink}'>clicking here</a>.");

    public Task SendPasswordResetCodeAsync(ApplicationUser user, string email, string resetCode)
        => SendEmailAsync(email, "Reset your FoodBudget password", $"Please reset your password using the following code: {resetCode}");
}
