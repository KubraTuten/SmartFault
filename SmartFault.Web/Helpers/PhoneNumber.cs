using System.Text.RegularExpressions;

namespace SmartFault.Web.Helpers;

// Telefon numaralarını E.164 biçimine normalize eder ve doğrular; varsayılan ülke Türkiye (+90).
// libphonenumber değildir: ülkenin sabit hane sayısı ve izinli ilk haneleri kontrol edilir.
public static class PhoneNumber
{
    public const string DefaultDialCode = "+90";

    // FixedNationalLength: ülkenin sabit ulusal hane sayısı, yoksa null (gevşek kontrol).
    // AllowedFirstDigits: ulusal numaranın başlayabileceği haneler; null ise kontrol edilmez.
    public sealed record Country(string DialCode, string Name, int? FixedNationalLength, string? AllowedFirstDigits = null);

    // Desteklenen ülke kodları. UI'daki açılır menüyü de bu liste besler.
    // Türkiye ilk sırada ve varsayılandır.
    public static readonly IReadOnlyList<Country> Countries = new List<Country>
    {
        // Türkiye: coğrafi (sabit hat) numaralar 2/3/4, mobil numaralar 5 ile başlar.
        // 0, 1, 6, 7, 8, 9 ile başlayan bir ulusal numara Türkiye'de yoktur.
        new("+90",  "Türkiye",               10, "2345"),
        new("+1",   "ABD / Kanada",          10),
        new("+44",  "Birleşik Krallık",      null),
        new("+49",  "Almanya",               null),
        new("+33",  "Fransa",                null),
        new("+31",  "Hollanda",              null),
        new("+39",  "İtalya",                null),
        new("+34",  "İspanya",               null),
        new("+7",   "Rusya / Kazakistan",    10),
        new("+380", "Ukrayna",               null),
        new("+971", "Birleşik Arap Emirlikleri",  null),
        new("+966", "Suudi Arabistan",       null),
        new("+994", "Azerbaycan",            null),
        new("+995", "Gürcistan",             null),
        new("+357", "Kıbrıs",                null),
    };

    private const int MaxE164Digits = 15; // E.164: ülke kodu + ulusal numara en fazla 15 hane

    // Sabit uzunluğu tanımlı olmayan ülkeler için sınırlar; 4-6 haneli abone numarası hiçbir ülkede yok.
    private const int LooseMinNationalDigits = 7;
    private const int LooseMaxNationalDigits = 14;

    private static readonly Regex FormattingChars = new(@"[\s\-().]", RegexOptions.Compiled);

    // Seçilen ülke kodu ve ham girişten E.164 üretir. Giriş açık uluslararası önek taşıyorsa
    // (+.. veya 00..) o ülke kodu seçileni geçersiz kılar.
    public static bool TryNormalize(string? dialCode, string? rawNumber, out string e164, out string error)
    {
        e164 = "";
        error = "";

        if (string.IsNullOrWhiteSpace(rawNumber))
        {
            error = "Telefon numarası zorunludur.";
            return false;
        }

        // Yalnızca biçim karakterleri (boşluk, tire, parantez, nokta) temizlenir.
        var cleaned = FormattingChars.Replace(rawNumber.Trim(), "");

        // "00" uluslararası öneki "+" ile eşdeğerdir.
        if (cleaned.StartsWith("00", StringComparison.Ordinal))
        {
            cleaned = "+" + cleaned[2..];
        }

        var isInternational = cleaned.StartsWith('+');
        var digits = isInternational ? cleaned[1..] : cleaned;

        if (digits.Length == 0 || !digits.All(char.IsDigit))
        {
            error = "Telefon numarası geçersiz karakterler içeriyor.";
            return false;
        }

        Country country;
        string national;

        if (isInternational)
        {
            var match = Countries
                .Where(c => digits.StartsWith(c.DialCode[1..], StringComparison.Ordinal))
                .OrderByDescending(c => c.DialCode.Length)
                .FirstOrDefault();

            if (match is null)
            {
                error = "Desteklenmeyen ülke kodu.";
                return false;
            }

            country = match;
            national = digits[(country.DialCode.Length - 1)..];
        }
        else
        {
            var selectedDial = (dialCode ?? "").Trim();
            if (selectedDial.Length == 0)
            {
                selectedDial = DefaultDialCode;
            }

            var selected = Countries.FirstOrDefault(c => c.DialCode == selectedDial);
            if (selected is null)
            {
                error = "Desteklenmeyen ülke kodu.";
                return false;
            }

            country = selected;

            // Ulusal gösterimdeki baştaki tek "0" (şehirlerarası önek) atılır.
            national = digits.StartsWith('0') ? digits[1..] : digits;
        }

        if (national.Length == 0)
        {
            error = "Telefon numarası geçerli değil.";
            return false;
        }

        if (country.FixedNationalLength is int fixedLen)
        {
            if (national.Length != fixedLen)
            {
                error = $"{country.Name} telefon numaraları ülke kodundan sonra {fixedLen} haneli olmalıdır.";
                return false;
            }
        }
        else if (national.Length is < LooseMinNationalDigits or > LooseMaxNationalDigits)
        {
            error = "Telefon numarası uzunluğu geçerli değil.";
            return false;
        }

        // İlk hane ülkenin numara planına uymalı; Türkiye için "0 ile başlayamaz" kuralını da kapsar.
        if (country.AllowedFirstDigits is string allowed && !allowed.Contains(national[0]))
        {
            error = $"{country.Name} telefon numaraları ülke kodundan sonra "
                  + $"{DescribeDigits(allowed)} ile başlar.";
            return false;
        }

        var totalDigits = (country.DialCode.Length - 1) + national.Length;
        if (totalDigits > MaxE164Digits)
        {
            error = "Telefon numarası çok fazla hane içeriyor.";
            return false;
        }

        e164 = country.DialCode + national;
        return true;
    }

    // İzin verilen ilk haneleri hata mesajında okunabilir hale getirir: "2345" -> "2, 3, 4 veya 5".
    private static string DescribeDigits(string digits)
        => digits.Length == 1
            ? digits
            : string.Join(", ", digits[..^1].ToCharArray()) + " veya " + digits[^1];

    // Saklanan E.164 değerini (ülke kodu, ulusal numara) olarak ayırır — düzenleme formları için.
    // Eşleşme yoksa varsayılan ülke kodu ve değer olduğu gibi döner.
    public static (string DialCode, string National) Split(string? e164)
    {
        var value = (e164 ?? "").Trim();
        if (!value.StartsWith('+'))
        {
            return (DefaultDialCode, value);
        }

        var digits = value[1..];
        var country = Countries
            .Where(c => digits.StartsWith(c.DialCode[1..], StringComparison.Ordinal))
            .OrderByDescending(c => c.DialCode.Length)
            .FirstOrDefault();

        return country is null
            ? (DefaultDialCode, value)
            : (country.DialCode, digits[(country.DialCode.Length - 1)..]);
    }
}
