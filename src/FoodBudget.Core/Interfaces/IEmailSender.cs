namespace FoodBudget.Core.Interfaces;

/// <summary>
/// Sends application emails such as account confirmation and password resets.
/// </summary>
public interface IEmailSender
{
    Task SendEmailAsync(string toEmail, string subject, string htmlMessage, CancellationToken cancellationToken = default);
}
