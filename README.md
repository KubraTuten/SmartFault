# SmartFault

Elektrik arızalarının bildirimi, iş emri yönetimi ve saha takibi için geliştirilmiş web uygulaması.

`ASP.NET Core MVC` · `ASP.NET Core Web API` · `SQL Server`

![Operasyon kontrol paneli](docs/ekranlar/operasyon-paneli.png)

## Özellikler

| Kullanıcı | İşlemler |
| --- | --- |
| **Müşteri** | Fotoğraf ve konumla arıza bildirimi, durum takibi, planlı kesintiler, hizmet puanlama |
| **Misafir** | Hesap açmadan arıza bildirimi, arıza numarasıyla takip |
| **Operasyon** | Arıza listesi ve haritası, iş emri ve ekip atama, planlı kesintiler, kullanıcılar, raporlar |
| **Saha** | Görev kabul, ret, bekletme ve tamamlama; not, fotoğraf ve malzeme ekleme |

| Müşteri | Saha |
| --- | --- |
| ![Müşteri ana sayfası](docs/ekranlar/musteri-ana-sayfa.png) | ![Saha görev ekranı](docs/ekranlar/saha-gorevi.jpg) |

<sub>Ekran görüntülerinde örnek veri kullanılmıştır.</sub>

## Mimari

```mermaid
flowchart LR
    T["Tarayıcı"] <-- "HTML + cookie" --> W["SmartFault.Web<br/>ASP.NET Core MVC"]
    W <-- "JSON + JWT" --> P["SmartFault.Api<br/>ASP.NET Core Web API"]
    P <-- "EF Core 8" --> S[("SQL Server")]
```

- **Web ve API ayrıdır.** Web veritabanına doğrudan erişmez, verileri API üzerinden okur ve yazar. İş kuralları API'dedir.
- **Yetki iki tarafta da kontrol edilir.** Web'de cookie, API'de JWT kullanılır.
- **Arıza ve iş emri birlikte ilerler.** İş emrinin durumu değiştiğinde arızanın durumu da güncellenir.
- **Fotoğraflar herkese açık değildir.** `wwwroot` dışında saklanır, yetki kontrolünden geçerek açılır.

## Kurulum

Gereksinimler: .NET 8 SDK, SQL Server veya LocalDB, `dotnet-ef`

```bash
dotnet ef database update --project SmartFault.Web
dotnet user-secrets set "Jwt:Key" "<en-az-32-baytlik-anahtar>" --project SmartFault.Api/SmartFault.Api

# İki ayrı terminalde
dotnet run --project SmartFault.Api/SmartFault.Api --launch-profile http
dotnet run --project SmartFault.Web
```

İlk kurulumda arıza kategorileri ve Operasyon hesabı da eklenmelidir: [Kurulum kılavuzu](docs/KURULUM.md)

## Testler

```bash
dotnet test SmartFault.Web/SmartFault.Web.sln
```

Web projesi için 117 xUnit birim testi vardır.

## Yapılacaklar

- Fotoğraftan yapay zekâ ile kategori ve öncelik önerisi
- SMS ile telefon doğrulamalı giriş
