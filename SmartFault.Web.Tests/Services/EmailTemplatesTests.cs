using System.Net;
using SmartFault.Web.Services;

namespace SmartFault.Web.Tests.Services;

public class EmailTemplatesTests
{
    private const string Link = "https://host/Account/SetPassword?token=abc123&purpose=Activation";

    [Fact]
    public void Activation_contains_the_link_and_a_validity_hint()
    {
        var html = EmailTemplates.Activation("Jane Doe", Link, hoursValid: 72);
        Assert.Contains(WebUtility.HtmlEncode(Link), html);
        Assert.Contains("72", html);
    }

    [Fact]
    public void PasswordReset_contains_the_link_and_a_validity_hint()
    {
        var html = EmailTemplates.PasswordReset("Jane Doe", Link, minutesValid: 60);
        Assert.Contains(WebUtility.HtmlEncode(Link), html);
        Assert.Contains("60", html);
    }

    [Fact]
    public void Recipient_name_is_html_encoded()
    {
        var html = EmailTemplates.Activation("<script>alert(1)</script>", Link, 72);
        Assert.DoesNotContain("<script>alert(1)</script>", html);
        Assert.Contains("&lt;script&gt;", html);
    }

    [Fact]
    public void Ampersand_in_the_link_is_encoded_for_html_attribute_context()
    {
        var html = EmailTemplates.PasswordReset("N", Link, 60);
        Assert.Contains("token=abc123&amp;purpose=Activation", html);
    }

    [Theory]
    [InlineData("temporary password")]
    [InlineData("your password is")]
    [InlineData("geçici şifre")]
    [InlineData("geçici parola")]
    public void Templates_never_disclose_a_plaintext_password(string phrase)
    {
        var a = EmailTemplates.Activation("N", Link, 72).ToLowerInvariant();
        var r = EmailTemplates.PasswordReset("N", Link, 60).ToLowerInvariant();
        var c = EmailTemplates.EmailConfirmation("N", ConfirmLink, 24).ToLowerInvariant();
        var t = EmailTemplates.RegistrationAttempt("N", LoginUrl, ForgotUrl).ToLowerInvariant();
        Assert.DoesNotContain(phrase, a);
        Assert.DoesNotContain(phrase, r);
        Assert.DoesNotContain(phrase, c);
        Assert.DoesNotContain(phrase, t);
    }

    private const string ConfirmLink = "https://host/Account/ConfirmEmail?token=xyz789";
    private const string LoginUrl = "https://host/Account/Login";
    private const string ForgotUrl = "https://host/Account/ForgotPassword";

    [Fact]
    public void EmailConfirmation_contains_the_link_and_a_validity_hint()
    {
        var html = EmailTemplates.EmailConfirmation("Ayşe Yılmaz", ConfirmLink, hoursValid: 24);
        Assert.Contains(WebUtility.HtmlEncode(ConfirmLink), html);
        Assert.Contains("24 saat", html);
        Assert.Contains("Hesabımı etkinleştir", html);
    }

    [Fact]
    public void EmailConfirmation_does_not_ask_for_a_password()
    {
        // Müşteri parolasını kayıtta belirledi; bağlantı yalnızca e-postayı doğrular.
        var html = EmailTemplates.EmailConfirmation("N", ConfirmLink, 24).ToLowerInvariant();
        Assert.DoesNotContain("parolamı belirle", html);
        Assert.DoesNotContain("yeni parola", html);
    }

    [Fact]
    public void EmailConfirmation_recipient_name_is_html_encoded()
    {
        var html = EmailTemplates.EmailConfirmation("<b>x</b>", ConfirmLink, 24);
        Assert.DoesNotContain("<b>x</b>", html);
        Assert.Contains("&lt;b&gt;x&lt;/b&gt;", html);
    }

    [Fact]
    public void RegistrationAttempt_links_to_login_and_forgot_password()
    {
        var html = EmailTemplates.RegistrationAttempt("Ayşe Yılmaz", LoginUrl, ForgotUrl);
        Assert.Contains(WebUtility.HtmlEncode(LoginUrl), html);
        Assert.Contains(WebUtility.HtmlEncode(ForgotUrl), html);
        // Başlık HtmlEncode'dan geçer ("ç" -> &#231;); metin çözülmüş hâliyle kontrol edilir.
        var text = WebUtility.HtmlDecode(html);
        Assert.Contains("kayıt olunmaya çalışıldı", text);
        Assert.Contains("yeni hesap açılmadı", text);
    }

    [Fact]
    public void RegistrationAttempt_carries_no_token_link()
    {
        // Kayıt denemesi kimseye hesap üzerinde yetki vermemeli.
        var html = EmailTemplates.RegistrationAttempt("N", LoginUrl, ForgotUrl);
        Assert.DoesNotContain("token=", html);
    }

    [Fact]
    public void RegistrationAttempt_recipient_name_is_html_encoded()
    {
        var html = EmailTemplates.RegistrationAttempt("<script>alert(1)</script>", LoginUrl, ForgotUrl);
        Assert.DoesNotContain("<script>alert(1)</script>", html);
        Assert.Contains("&lt;script&gt;", html);
    }
}
