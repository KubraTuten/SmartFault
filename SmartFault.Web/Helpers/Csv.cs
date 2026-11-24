using System.Text;

namespace SmartFault.Web.Helpers;

// CSV dışa aktarımlarının ortak yardımcıları: RFC 4180 kaçışları, formül enjeksiyonu koruması
// ve Excel'in Türkçe karakterleri doğru okuması için UTF-8 BOM.
public static class Csv
{
    // Tek bir CSV hücresi: =,+,-,@ ile başlayan değerlere ' eklenir; virgül/tırnak/satır sonu
    // içeren değer çift tırnağa alınır.
    public static string Cell(string? value)
    {
        var text = value ?? "";

        if (text.Length > 0 && (text[0] is '=' or '+' or '-' or '@'))
        {
            text = "'" + text;
        }

        if (text.IndexOfAny(new[] { ',', '\"', '\n', '\r' }) >= 0)
        {
            text = "\"" + text.Replace("\"", "\"\"") + "\"";
        }

        return text;
    }

    // CSV metnini indirilecek dosya baytlarına çevirir; başa UTF-8 BOM ekler.
    public static byte[] ToFileBytes(string content)
        => Encoding.UTF8.GetPreamble()
            .Concat(Encoding.UTF8.GetBytes(content))
            .ToArray();
}
