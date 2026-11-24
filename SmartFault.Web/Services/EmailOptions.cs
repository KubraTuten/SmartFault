namespace SmartFault.Web.Services;

// "Email" bölümünden bağlanır. SMTP kullanıcı adı/parola committed dosyalarda tutulmaz,
// ortam değişkeni veya user-secrets ile verilir. Host boşsa LogOnlyEmailSender kullanılır.
public class EmailOptions
{
    public const string SectionName = "Email";

    /* SMTP sunucu adresi. Boş ise gerçek gönderim yapılmaz (LogOnlyEmailSender). */
    public string Host { get; set; } = "";

    /* SMTP portu. 587 (STARTTLS) yaygın; 465 (implicit TLS); 25 (şifrelemesiz relay). */
    public int Port { get; set; } = 587;

    /* Gönderen adresi (ör. no-reply@sirket.com). Host ile birlikte zorunlu. */
    public string FromAddress { get; set; } = "";

    /* Gönderen görünen adı (ör. "SmartFault"). */
    public string FromName { get; set; } = "SmartFault";

    // StartTls: 587+STARTTLS (varsayılan). SslOnConnect: 465+implicit TLS.
    // None: yalnızca güvenilir bir yerel ağ için, internete açık SMTP'de kullanılmaz.
    public EmailSecurity Security { get; set; } = EmailSecurity.StartTls;

    /* SMTP kimlik doğrulama bilgileri. Bu dosyadan DEĞİL, ortam değişkeni /
       user-secrets üzerinden gelir. Boş ise kimliksiz (anonim) gönderim denenir. */
    public string UserName { get; set; } = "";
    public string Password { get; set; } = "";

    /* Host ve FromAddress dolu ise gerçek SMTP gönderimi yapılandırılmış sayılır. */
    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(Host) && !string.IsNullOrWhiteSpace(FromAddress);
}

public enum EmailSecurity
{
    StartTls,
    SslOnConnect,
    None
}
