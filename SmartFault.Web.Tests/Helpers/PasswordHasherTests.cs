using SmartFault.Web.Helpers;

namespace SmartFault.Web.Tests.Helpers;

public class PasswordHasherTests
{
    [Fact]
    public void Hash_then_Verify_round_trips()
    {
        var hash = PasswordHasher.Hash("a-real-password-1");
        Assert.True(PasswordHasher.Verify("a-real-password-1", hash));
    }

    [Fact]
    public void Verify_rejects_the_wrong_password()
    {
        var hash = PasswordHasher.Hash("a-real-password-1");
        Assert.False(PasswordHasher.Verify("a-real-password-2", hash));
    }

    [Fact]
    public void Hash_uses_a_random_salt_so_two_hashes_of_the_same_password_differ()
    {
        Assert.NotEqual(PasswordHasher.Hash("same"), PasswordHasher.Hash("same"));
    }

    [Fact]
    public void Hash_format_is_iterations_dot_salt_dot_hash()
    {
        var parts = PasswordHasher.Hash("x").Split('.');
        Assert.Equal(3, parts.Length);
        Assert.Equal("100000", parts[0]);
        Assert.NotEmpty(parts[1]);
        Assert.NotEmpty(parts[2]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-hash")]
    [InlineData("100000.only-two-parts")]
    [InlineData("notanumber.c2FsdA==.aGFzaA==")]
    [InlineData("100000.###.###")]   // non-base64 segments
    public void Verify_returns_false_for_a_malformed_stored_hash(string stored)
        => Assert.False(PasswordHasher.Verify("whatever", stored));

    [Fact]
    public void Verify_is_case_sensitive()
    {
        var hash = PasswordHasher.Hash("CaseMatters1");
        Assert.False(PasswordHasher.Verify("casematters1", hash));
    }
}
