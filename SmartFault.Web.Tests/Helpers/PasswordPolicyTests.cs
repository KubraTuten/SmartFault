using SmartFault.Web.Helpers;

namespace SmartFault.Web.Tests.Helpers;

public class PasswordPolicyTests
{
    [Fact]
    public void Accepts_a_reasonable_password()
    {
        var ok = PasswordPolicy.Validate("Correct horse staple 92", "user@example.com", "Jane Doe", out var err);
        Assert.True(ok);
        Assert.Equal("", err);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("short7")]      // 6 chars
    [InlineData("1234567")]     // 7 chars
    public void Rejects_too_short(string? pw)
    {
        Assert.False(PasswordPolicy.Validate(pw, "u@e.com", "Name", out var err));
        Assert.Contains("en az", err);
    }

    [Fact]
    public void Rejects_too_long()
    {
        var pw = new string('a', InputLimits.PasswordMax + 1);
        Assert.False(PasswordPolicy.Validate(pw, "u@e.com", "Name", out var err));
        Assert.Contains("en fazla", err);
    }

    [Theory]
    [InlineData("password123")]
    [InlineData("PASSWORD123")]   // case-insensitive common list
    [InlineData("smartfault")]
    [InlineData("qwerty123")]
    public void Rejects_common_passwords(string pw)
    {
        Assert.False(PasswordPolicy.Validate(pw, "u@e.com", "Name", out var err));
        Assert.Contains("yaygın", err);
    }

    [Fact]
    public void Rejects_password_equal_to_email()
    {
        Assert.False(PasswordPolicy.Validate("someone@example.com", "someone@example.com", "Name", out var err));
        Assert.Contains("e-posta", err);
    }

    [Fact]
    public void Rejects_password_equal_to_email_local_part()
    {
        // local part must be >= 8 chars, otherwise the length rule fires first
        Assert.False(PasswordPolicy.Validate("janedeveloper", "janedeveloper@example.com", "Name", out var err));
        Assert.Contains("e-posta", err);
    }

    [Fact]
    public void Rejects_password_equal_to_name_without_spaces_case_insensitive()
    {
        // "janedover" (9 chars) clears the length rule, then hits the name rule
        Assert.False(PasswordPolicy.Validate("JANEDOVER", "u@e.com", "Jane Dover", out var err));
        Assert.Contains("adınız", err);
    }

    [Fact]
    public void Null_email_and_name_do_not_throw()
    {
        Assert.True(PasswordPolicy.Validate("a-fine-passphrase", null, null, out _));
    }
}
