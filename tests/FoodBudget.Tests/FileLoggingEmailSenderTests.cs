using FoodBudget.Infrastructure.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace FoodBudget.Tests;

public class FileLoggingEmailSenderTests
{
    [Fact]
    public async Task SendEmailAsync_WritesMessageToLogFile()
    {
        var tempLog = Path.Combine(Path.GetTempPath(), $"fb-email-{Guid.NewGuid():N}.log");
        try
        {
            var sender = new FileLoggingEmailSender(NullLogger<FileLoggingEmailSender>.Instance, tempLog);

            await sender.SendEmailAsync("user@example.com", "Reset Password", "<p>Click link</p>");

            Assert.True(File.Exists(tempLog));
            var content = await File.ReadAllTextAsync(tempLog);
            Assert.Contains("user@example.com", content);
            Assert.Contains("Reset Password", content);
            Assert.Contains("<p>Click link</p>", content);
        }
        finally
        {
            if (File.Exists(tempLog))
            {
                File.Delete(tempLog);
            }
        }
    }
}
