# SmartFault

Elektrik dağıtım şirketi için akıllı arıza yönetim sistemi. Müşteriler ve misafir
kullanıcılar arıza bildirir, operasyon ekibi arızaları sınıflandırıp iş emri oluşturur,
saha ekipleri de iş emirlerini tamamlanana kadar yürütür.

## Mimari

```
Tarayıcı ──► SmartFault.Web (ASP.NET Core MVC) ──HTTP/JSON + JWT──► SmartFault.Api (ASP.NET Core Web API) ──► SQL Server
```

| Proje | Görevi |
| --- | --- |
| `SmartFault.Web` | MVC uygulaması: Razor view'lar, cookie authentication, role göre ayrılmış area'lar. Veriyi typed `HttpClient` servisleriyle API üzerinden okur ve yazar (`SmartFault.Web/Services/Api/`). Entity Framework Core migration'ları da bu projededir (`SmartFault.Web/Migrations/`). |
| `SmartFault.Api` | Web API: SQL Server üzerinde Entity Framework Core 8, JWT bearer authentication, Swagger. İş kuralları, denetim kaydı ve bildirimler burada çalışır. |
| `SmartFault.Web.Tests` | Yardımcı sınıflar, parola politikası, telefon numarası, e-posta şablonları ve durum kuralları için xUnit testleri. |

## Portallar

| Portal | Kullanıcı | Özellikler |
| --- | --- | --- |
| **Misafir** | Hesabı olmayan herkes | Arıza bildirme, arıza numarasıyla bildirimi takip etme. |
| **Müşteri** | Kayıtlı müşteriler | Fotoğraf ve harita konumuyla arıza bildirme, kendi bildirimlerini takip etme, planlı kesintiler, bildirimler. |
| **Operasyon** | Kontrol merkezi ve yöneticiler | Gösterge paneli, arıza kaydı, yapay zekâ analiz incelemesi, iş emirleri, planlı kesintiler, ekipler, kullanıcılar, arama, raporlar, denetim kayıtları. |
| **Saha** | Saha ekipleri | Atanan görevler, görev akışı (kabul, yola çıkış, çalışma, tamamlama), planlı işler, fotoğraf ve not ekleme. |

## Temel özellikler

- **Kimlik doğrulama:** Giriş, e-posta doğrulamalı müşteri kaydı, e-postayla hesap aktivasyonu ve parola sıfırlama, hesap kilitleme, parola politikası, PBKDF2 ile parola hash'leme. JWT'yi API üretir, Web onu authentication cookie'sinde saklar.
- **İş emri akışı:** Kabul, reddetme, bekletme, devam ettirme, devretme ve destek ekibi ekleme; personelin iş yüküne göre atama.
- **Harita:** Leaflet haritası; Nominatim uyumlu bir geocoding sağlayıcısıyla (varsayılan LocationIQ) adres arama ve autocomplete.
- **Arıza fotoğrafları:** Magic bytes ile doğrulanır, `wwwroot` dışında (`SmartFault.Web/storage/`) saklanır ve yalnızca yetki kontrolü yapan bir controller üzerinden sunulur.
- **Telefon numaraları:** Web ve API, telefon numarasını kaydetmeden önce E.164 biçimine (`+905XXXXXXXXX`) normalize eder ve ülke koduna göre doğrular. Varsayılan ülke Türkiye'dir. Geçersiz numarayla API'ye gelen istek 400 ile reddedilir.
- **E-posta:** MailKit ile SMTP; gerçek bir sunucuyla (Gmail) denendi ve çalışıyor. Development ortamında SMTP ayarlanmamışsa e-postalar gönderilmez, uygulama loguna yazılır.
- **Güvenlik:** Antiforgery token, Content Security Policy, rate limiting, reverse proxy için forwarded header desteği. Bootstrap, Bootstrap Icons, yazı tipleri, Chart.js ve görseller yereldir; Content Security Policy yalnızca harita karoları için `tile.openstreetmap.org` adresine izin verir.
- **Loglama:** Serilog ile konsola ve günlük dönen dosyalara (`SmartFault.Web/logs/`) log; veri değiştiren her işlem için veritabanında denetim kaydı.
- **Yapay zekâ sınıflandırması:** Yapay zekâ yalnızca kategori ve öncelik önerir, kararı her zaman operatör verir. Dış görüntü sınıflandırma servisi `SmartFault.Web/Services/IAiClassificationService.cs` arayüzüyle tanımlıdır ve henüz bağlı değildir.

## Gereksinimler

- .NET 8 SDK
- SQL Server veya SQL Server LocalDB
- `dotnet-ef` aracı (`dotnet tool install --global dotnet-ef`)

## Sıfırdan kurulum

Uygulama başlarken veritabanını otomatik oluşturmaz ve içine başlangıç verisi eklemez.
Aşağıdaki adımlar boş bir veritabanından çalışan bir sisteme kadar gereken her şeyi kapsar.
Bütün komutlar depo kökünden çalıştırılır.

### 1. Bağlantı dizesi

İki proje de `ConnectionStrings:DefaultConnection` değerini kullanır. Varsayılan değer,
Windows kimlik doğrulamasıyla LocalDB üzerindeki `SmartFault` veritabanıdır:

- `SmartFault.Web/appsettings.json`
- `SmartFault.Api/SmartFault.Api/appsettings.json`

Farklı bir SQL Server kullanılacaksa iki dosyadaki değer birlikte değiştirilir. Şifre
içeren bir bağlantı dizesi bu dosyalara yazılmaz; user secrets veya
`ConnectionStrings__DefaultConnection` ortam değişkeniyle verilir.

### 2. Veritabanı şeması

```bash
dotnet ef database update --project SmartFault.Web
```

### 3. Gizli değerler

Bu değerler `appsettings.json` dosyalarında tutulmaz. Geliştirmede user secrets ile,
production'da ortam değişkeniyle (`Jwt__Key`, `Geocoding__ApiKey`, `Email__UserName`,
`Email__Password`) verilir.

```bash
# Zorunlu: JWT imzalama anahtarı, en az 32 bayt
dotnet user-secrets set "Jwt:Key" "<uzun-rastgele-deger>" --project SmartFault.Api/SmartFault.Api

# Geocoding (isteğe bağlı) ve SMTP (Development dışında zorunlu)
dotnet user-secrets set "Geocoding:ApiKey" "<anahtar>" --project SmartFault.Web
dotnet user-secrets set "Email:UserName" "<kullanici>" --project SmartFault.Web
dotnet user-secrets set "Email:Password" "<parola>" --project SmartFault.Web
```

`Jwt:Key` tanımlı değilse API açılmaz ve nasıl ayarlanacağını söyleyen bir hata verir.
Development dışındaki ortamlarda `Email:Host` ve `Email:FromAddress` verilmemişse Web de
açılmaz. Development ortamında SMTP yoksa e-postalar gönderilmez, uygulama loguna yazılır.

### 4. Arıza kategorileri

Kategorilerin uygulama içinde bir yönetim ekranı yoktur, SQL ile eklenir. Arıza kaydı
kategorisiz açılamaz: API, tabloda bulunmayan bir kategoriyle gelen arızayı "Geçersiz
kategori" ile reddeder. Bu yüzden bu adım atlanırsa hiçbir arıza bildirilemez. `Diğer`
kategorisinin adı kodda sabit olarak kullanılır (bu kategori seçilince daha ayrıntılı
açıklama istenir), bu yüzden bu ad birebir aynı yazılmalıdır.

```sql
INSERT INTO Categories (Name, Active) VALUES
(N'Direk Hasarı', 1),
(N'Trafo Arızası', 1),
(N'Enerji Hattı Kopması', 1),
(N'İzolatör Hasarı', 1),
(N'Sokak Aydınlatması Arızası', 1),
(N'Sayaç Arızası', 1),
(N'Kablo Arızası', 1),
(N'Diğer', 1);
```

### 5. Uygulamaları çalıştırma

Önce API, sonra Web başlatılır:

```bash
dotnet run --project SmartFault.Api/SmartFault.Api --launch-profile http   # http://localhost:5108, Swagger: /swagger
dotnet run --project SmartFault.Web                                         # https://localhost:53894
```

Web, API'ye `SmartFault.Web/appsettings.json` içindeki `Api:BaseUrl` adresinden bağlanır.

**Canlı ortam notu:** API yalnızca Web tarafından, aynı makineden çağrılmak üzere
tasarlanmıştır. Canlı ortamda API yalnızca loopback adresini dinlemelidir:

```bash
ASPNETCORE_URLS=http://127.0.0.1:5108
```

5108 portu güvenlik duvarında dışarıya kapalı tutulmalıdır. API, `X-Client-Ip` başlığını
yalnızca 127.0.0.1 veya ::1 adresinden gelen isteklerde dikkate alır.

### 6. İlk Operasyon hesabı

Uygulamada kayıt ekranı yalnızca müşteri hesabı açar. Operasyon ve saha hesaplarını bir
Operasyon kullanıcısı davet eder. Bu yüzden ilk Operasyon hesabı tek bir SQL komutuyla
oluşturulur:

1. Web uygulamasında `/Account/Register` sayfasından normal bir hesap açın. Parola,
   uygulamanın parola politikasına göre kontrol edilir ve hash'lenerek saklanır. Kayıttan
   sonra oturum açılmaz; hesap e-posta doğrulanana kadar pasif kalır.
2. Kayıt e-postasındaki "Hesabımı etkinleştir" bağlantısını açın ve sayfadaki düğmeye
   basın. Development ortamında SMTP ayarlanmamışsa e-posta gönderilmez; bağlantı dahil
   e-postanın tamamı Web uygulamasının loguna (konsol ve `SmartFault.Web/logs/`) yazılır,
   bağlantı oradan kopyalanır.
3. Bu hesabın rolünü veritabanında Operasyon yapın:

   ```sql
   UPDATE Users SET Role = N'Operations' WHERE Email = N'<kayit-olurken-kullanilan-e-posta>';
   ```

4. Aynı e-posta ve parolayla Operasyon portalını seçerek giriş yapın.

### 7. Ekipler, personel ve diğer kullanıcılar

Bundan sonraki her şey uygulama içinden, Operasyon portalında yapılır:

- **Ekipler ve personel:** Operasyon > Ekipler ekranından personel eklenir. Personelin ekip adı yazılır; o adla bir ekip yoksa otomatik oluşturulur.
- **Saha kullanıcıları:** Personel eklenirken e-posta da girilirse o personel için bir saha hesabı davet edilir. Var olan bir personele sonradan hesap açmak için Operasyon > Kullanıcılar ekranında saha rolü seçilip personel bağlanır.
- **Yeni Operasyon kullanıcıları:** Operasyon > Kullanıcılar ekranından davet edilir.
- **Müşteri kaydı ve e-posta doğrulaması:** Müşteri kaydında e-posta doğrulaması zorunludur. Hesap pasif açılır ve e-postadaki bağlantı (24 saat geçerli, tek kullanımlık) ile etkinleşir; doğrulanmadan giriş yapılamaz. Doğrulanmamış hesapla giriş denenirse "E-postanızı doğrulayın" uyarısı ve "Bağlantıyı yeniden gönder" düğmesi çıkar; doğrulama bekleyen hesap "Şifremi unuttum" kullanırsa da doğrulama e-postası gönderilir. Kayıt ekranı adresin daha önce kayıtlı olup olmadığını göstermez; kayıtlı bir adresle kayıt denenirse yeni hesap açılmaz ve adresin sahibine bilgi e-postası gider.
- **Aktivasyon:** Davet edilen hesap, davet e-postasındaki bağlantıyla parolasını belirleyip aktifleşir. Development ortamında SMTP ayarlanmamışsa aktivasyon bağlantısı davet sonrasında ekranda gösterilir ve uygulama loguna yazılır.

## Testler

```bash
dotnet test SmartFault.Web/SmartFault.Web.sln
```

## Notlar

- `SmartFault.Web/storage/` ve `SmartFault.Web/logs/` klasörleri çalışma sırasında uygulama tarafından oluşturulur ve depoya dahil edilmez.
- Sayfaların kullandığı bütün dosyalar depodadır ve CDN kullanılmaz: Bootstrap 5.3.3, Bootstrap Icons 1.11.3, Chart.js 4.4.1, Leaflet ve jQuery doğrulama kütüphaneleri `SmartFault.Web/wwwroot/lib/`, IBM Plex Sans ile JetBrains Mono yazı tipleri `SmartFault.Web/wwwroot/lib/fonts/`, giriş sayfası fotoğrafı `SmartFault.Web/wwwroot/img/` altındadır. Uygulama internet bağlantısı olmadan da düzgün görünür; yalnızca harita karoları OpenStreetMap'ten yüklendiği için internet ister. Lisans dosyaları kütüphanelerin klasörlerindedir.
- Giriş yapmamış kullanıcıların gördüğü sayfalar (giriş, kayıt, parola, misafir ve hata sayfaları) ortak `SmartFault.Web/Views/Shared/_AuthLayout.cshtml` düzenini kullanır.

## Geliştirme aşamasında

- **Görüntü işleme ve yapay zekâ ile fotoğraftan arıza tahmini:** Arıza fotoğrafından kategori ve öncelik önerecek dış servis `SmartFault.Web/Services/IAiClassificationService.cs` arayüzüyle tanımlıdır, ancak henüz bir implementasyonu yoktur ve uygulamaya bağlı değildir. `appsettings.json` içindeki `AiApi` bölümü bu entegrasyon için ayrılmıştır.
- **SMS ile telefon doğrulamalı giriş:** Planlanıyor; kod tarafında henüz bir çalışma yoktur.
