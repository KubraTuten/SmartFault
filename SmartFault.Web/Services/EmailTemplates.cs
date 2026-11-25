using System.Net;

namespace SmartFault.Web.Services;

// E-posta HTML gövdeleri; harici şablon motoru yok, kullanıcı verisi HtmlEncode ile kodlanır.
// Hiçbiri düz parola içermez, yalnızca tek kullanımlık bağlantı taşır.
public static class EmailTemplates
{
    private static string Layout(string title, string innerHtml) => $@"
<div style=""font-family:Segoe UI,Roboto,Helvetica,Arial,sans-serif;max-width:520px;margin:0 auto;color:#1f2937"">
  <h2 style=""color:#111827;font-size:18px"">{WebUtility.HtmlEncode(title)}</h2>
  {innerHtml}
  <hr style=""border:none;border-top:1px solid #e5e7eb;margin:24px 0"">
  <p style=""font-size:12px;color:#6b7280"">
    Bu e-posta SmartFault tarafından otomatik gönderildi. Bu isteği siz yapmadıysanız
    e-postayı yok sayabilirsiniz.
  </p>
</div>";

    private static string Button(string url, string text) => $@"
  <p style=""margin:24px 0"">
    <a href=""{WebUtility.HtmlEncode(url)}""
       style=""background:#2563eb;color:#fff;text-decoration:none;padding:10px 18px;border-radius:6px;display:inline-block"">
      {WebUtility.HtmlEncode(text)}
    </a>
  </p>
  <p style=""font-size:13px;color:#6b7280"">
    Buton çalışmazsa bu bağlantıyı tarayıcınıza yapıştırın:<br>
    <span style=""word-break:break-all"">{WebUtility.HtmlEncode(url)}</span>
  </p>";

    /* Yeni hesap: kullanıcının kendi parolasını belirlemesi için aktivasyon bağlantısı. */
    public static string Activation(string name, string link, int hoursValid)
    {
        var inner = $@"
  <p>Merhaba {WebUtility.HtmlEncode(name)},</p>
  <p>SmartFault'ta sizin için bir hesap oluşturuldu. Hesabınızı etkinleştirmek ve
     kendi parolanızı belirlemek için aşağıdaki bağlantıyı kullanın.</p>
  {Button(link, "Parolamı belirle")}
  <p style=""font-size:13px;color:#6b7280"">Bu bağlantı {hoursValid} saat geçerlidir ve yalnızca bir kez kullanılabilir.</p>";
        return Layout("SmartFault hesabınızı etkinleştirin", inner);
    }

    /* Parola sıfırlama: kullanıcı "şifremi unuttum" isteği yaptığında veya
       yönetici sıfırlama başlattığında gönderilir. */
    public static string PasswordReset(string name, string link, int minutesValid)
    {
        var inner = $@"
  <p>Merhaba {WebUtility.HtmlEncode(name)},</p>
  <p>Hesabınız için parola sıfırlama isteği alındı. Yeni bir parola belirlemek için
     aşağıdaki bağlantıyı kullanın.</p>
  {Button(link, "Yeni parola belirle")}
  <p style=""font-size:13px;color:#6b7280"">Bu bağlantı {minutesValid} dakika geçerlidir ve yalnızca bir kez kullanılabilir.
     Bu isteği siz yapmadıysanız mevcut parolanız değişmez.</p>";
        return Layout("Parola sıfırlama", inner);
    }

    /* Müşteri kaydı: parola kayıtta belirlendi, bağlantı yalnızca e-postayı doğrular. */
    public static string EmailConfirmation(string name, string link, int hoursValid)
    {
        var inner = $@"
  <p>Merhaba {WebUtility.HtmlEncode(name)},</p>
  <p>SmartFault'a kaydolduğunuz için teşekkürler. Hesabınızı etkinleştirmek için
     e-posta adresinizi aşağıdaki bağlantıyla doğrulayın.</p>
  {Button(link, "Hesabımı etkinleştir")}
  <p style=""font-size:13px;color:#6b7280"">Bu bağlantı {hoursValid} saat geçerlidir ve yalnızca bir kez kullanılabilir.</p>";
        return Layout("E-posta adresinizi doğrulayın", inner);
    }

    /* Kayıtlı bir adresle yeniden kayıt denendi: yeni hesap açılmadı, sahibine haber verilir. */
    public static string RegistrationAttempt(string name, string loginUrl, string forgotPasswordUrl)
    {
        var inner = $@"
  <p>Merhaba {WebUtility.HtmlEncode(name)},</p>
  <p>Bu e-posta adresiyle SmartFault'ta yeni bir hesap açılmaya çalışıldı. Adres zaten
     bir hesaba kayıtlı olduğu için yeni hesap açılmadı ve mevcut hesabınızda hiçbir şey değişmedi.</p>
  <p>Bu deneme sizseniz mevcut hesabınızla giriş yapabilirsiniz:</p>
  {Button(loginUrl, "Giriş yap")}
  <p style=""font-size:13px;color:#6b7280"">Parolanızı hatırlamıyorsanız
     <a href=""{WebUtility.HtmlEncode(forgotPasswordUrl)}"">Şifremi unuttum</a> sayfasından yeni bir parola belirleyebilirsiniz.
     Bu deneme siz değilseniz bir şey yapmanız gerekmez.</p>";
        return Layout("Bu adresle kayıt olunmaya çalışıldı", inner);
    }
}
