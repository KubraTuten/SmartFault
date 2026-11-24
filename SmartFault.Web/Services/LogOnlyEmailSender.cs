namespace SmartFault.Web.Services;

// SMTP yapılandırılmadığında kullanılır; dışarıya hiçbir şey göndermez, içeriği loga yazar.
public class LogOnlyEmailSender : IEmailSender
{
    private readonly ILogger<LogOnlyEmailSender> _logger;

    public LogOnlyEmailSender(ILogger<LogOnlyEmailSender> logger)
    {
        _logger = logger;
    }

    public Task SendAsync(
        string toAddress,
        string toName,
        string subject,
        string htmlBody,
        CancellationToken ct = default)
    {
        _logger.LogWarning(
            "SMTP is not configured — no email was sent. " +
            "Intended recipient: {ToAddress} ({ToName}). Subject: {Subject}.\n" +
            "--- BEGIN EMAIL BODY ---\n{HtmlBody}\n--- END EMAIL BODY ---",
            toAddress, toName, subject, htmlBody);

        return Task.CompletedTask;
    }
}
