namespace BOMCraft.Api.Services;

public interface IEmailSender
{
    Task SendPasswordResetAsync(string email, string token);
}

public class ConsoleEmailSender : IEmailSender
{
    private readonly IConfiguration _config;
    private readonly ILogger<ConsoleEmailSender> _logger;

    public ConsoleEmailSender(IConfiguration config, ILogger<ConsoleEmailSender> logger)
    {
        _config = config;
        _logger = logger;
    }

    public Task SendPasswordResetAsync(string email, string token)
    {
        var baseUrl = _config["Frontend:BaseUrl"] ?? "http://localhost:5173";
        var link = $"{baseUrl}/reset-password?token={Uri.EscapeDataString(token)}";
        _logger.LogInformation("Password reset for {Email}: {Link}", email, link);
        return Task.CompletedTask;
    }
}
