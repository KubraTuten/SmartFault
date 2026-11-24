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
        Assert.DoesNotContain(phrase, a);
        Assert.DoesNotContain(phrase, r);
    }
}
