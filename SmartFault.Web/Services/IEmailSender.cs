namespace SmartFault.Web.Services;

// Tek HTML e-posta gönderir. SmtpEmailSender gerçek gönderim yapar, LogOnlyEmailSender
// SMTP yoksa içeriği loga yazar; çağıran bu ayrımı bilmez.
public interface IEmailSender
{
    Task SendAsync(
        string toAddress,
        string toName,
        string subject,
        string htmlBody,
        CancellationToken ct = default);
}
