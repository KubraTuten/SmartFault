using SmartFault.Web.Helpers;

namespace SmartFault.Web.Tests.Helpers;

public class PhoneNumberTests
{
    [Theory]
    [InlineData("+90", "0532 111 22 33", "+905321112233")]
    [InlineData("+90", "532 111 22 33", "+905321112233")]
    [InlineData("+90", "+90 532 111 22 33", "+905321112233")]
    [InlineData("+90", "0090 532 111 22 33", "+905321112233")]
    [InlineData("+90", "(532) 111-22-33", "+905321112233")]
    public void Turkish_numbers_normalise_to_E164(string dial, string raw, string expected)
    {
        Assert.True(PhoneNumber.TryNormalize(dial, raw, out var e164, out var err), err);
        Assert.Equal(expected, e164);
    }

    [Fact]
    public void US_number_needs_exactly_10_national_digits()
    {
        Assert.True(PhoneNumber.TryNormalize("+1", "212 555 0100", out var e164, out _));
        Assert.Equal("+12125550100", e164);
        Assert.False(PhoneNumber.TryNormalize("+1", "212 555 010", out _, out _));   // 9 digits
    }

    [Fact]
    public void Explicit_international_prefix_overrides_the_selected_country()
    {
        // Selected +90 but the number carries +1 -> treated as US.
        Assert.True(PhoneNumber.TryNormalize("+90", "+1 212 555 0100", out var e164, out _));
        Assert.Equal("+12125550100", e164);
    }

    [Fact]
    public void Loose_country_accepts_7_to_14_national_digits()
    {
        Assert.True(PhoneNumber.TryNormalize("+44", "7911123456", out _, out _));
        Assert.False(PhoneNumber.TryNormalize("+44", "123", out _, out _));           // too short
        Assert.False(PhoneNumber.TryNormalize("+44", "123456", out _, out _));        // 6 digits, below the new floor
        Assert.False(PhoneNumber.TryNormalize("+44", new string('7', 15), out _, out _)); // too long
    }

    // Türkiye'de coğrafi numaralar 2/3/4, mobil numaralar 5 ile başlar. Bunlar
    // 10 haneli oldukları için ESKİ kod hepsini kabul ediyordu — asıl düzeltilen hata.
    [Theory]
    [InlineData("1111111111")]
    [InlineData("1234567890")]
    [InlineData("9999999999")]
    [InlineData("6321112233")]
    [InlineData("7321112233")]
    [InlineData("8321112233")]
    public void Turkish_numbers_with_an_impossible_first_digit_are_rejected(string raw)
    {
        Assert.False(PhoneNumber.TryNormalize("+90", raw, out _, out var err));
        Assert.Contains("2, 3, 4 veya 5", err);
    }

    // Sabit hat kabul edilir (alan kodları 2xx / 3xx / 4xx).
    [Theory]
    [InlineData("212 555 01 00", "+902125550100")]
    [InlineData("312 555 01 00", "+903125550100")]
    [InlineData("442 555 01 00", "+904425550100")]
    public void Turkish_landline_numbers_are_accepted(string raw, string expected)
    {
        Assert.True(PhoneNumber.TryNormalize("+90", raw, out var e164, out var err), err);
        Assert.Equal(expected, e164);
    }

    // Baştaki tek "0" ulusal gösterimde atılır; ama açık uluslararası önekle
    // gelen "+90 0532..." 10 hane olduğu için uzunluk kontrolünü geçer ve
    // yalnızca ilk hane kuralına takılır.
    [Fact]
    public void Turkish_number_cannot_start_with_zero_after_the_country_code()
        => Assert.False(PhoneNumber.TryNormalize("+90", "+90 0532 111 223", out _, out _));

    // İlk hane kuralı yalnızca tanımlı olduğu ülkede uygulanır; diğerleri etkilenmez.
    [Fact]
    public void First_digit_rule_does_not_apply_to_countries_without_one()
        => Assert.True(PhoneNumber.TryNormalize("+49", "1701112233", out _, out _));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Empty_input_is_rejected(string? raw)
    {
        Assert.False(PhoneNumber.TryNormalize("+90", raw, out _, out var err));
        Assert.NotEqual("", err);
    }

    [Fact]
    public void Non_digit_content_is_rejected()
        => Assert.False(PhoneNumber.TryNormalize("+90", "532-abc-1234", out _, out _));

    [Fact]
    public void Unsupported_country_code_is_rejected()
        => Assert.False(PhoneNumber.TryNormalize("+999", "5321112233", out _, out _));

    [Fact]
    public void Empty_dial_code_defaults_to_Turkey()
    {
        Assert.True(PhoneNumber.TryNormalize("", "5321112233", out var e164, out _));
        Assert.Equal("+905321112233", e164);
    }

    [Fact]
    public void Split_round_trips_a_normalised_value()
    {
        var (dial, national) = PhoneNumber.Split("+905321112233");
        Assert.Equal("+90", dial);
        Assert.Equal("5321112233", national);
    }
}
