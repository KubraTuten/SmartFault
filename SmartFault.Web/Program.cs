
using System.Globalization;
using System.Net;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Serilog;
using SmartFault.Web.Data;
using SmartFault.Web.Services;
using SmartFault.Web.Services.Api;

var builder = WebApplication.CreateBuilder(args);

// Serilog teknik hata ve exception loglarını tutar. Kullanıcı işlemlerinin
// denetim kaydı (Logs tablosu) SmartFault.Api üzerinden yazılır.
builder.Host.UseSerilog((context, services, configuration) => configuration
    .ReadFrom.Configuration(context.Configuration)
    .ReadFrom.Services(services));

builder.Services.AddControllersWithViews(options =>
{
    // Framework'ün ürettiği İngilizce bağlama/doğrulama mesajları Türkçeleştirilir;
    // DataAnnotations öznitelikleri kendi ErrorMessage'ını taşır.
    var p = options.ModelBindingMessageProvider;
    p.SetValueMustNotBeNullAccessor(_ => "Bu alan zorunludur.");
    p.SetMissingBindRequiredValueAccessor(field => $"'{field}' alanı için bir değer gönderilmedi.");
    p.SetMissingKeyOrValueAccessor(() => "Bir değer gereklidir.");
    p.SetMissingRequestBodyRequiredValueAccessor(() => "İstek gövdesi boş olamaz.");
    p.SetValueMustBeANumberAccessor(field => $"'{field}' alanı bir sayı olmalıdır.");
    p.SetNonPropertyValueMustBeANumberAccessor(() => "Değer bir sayı olmalıdır.");
    p.SetAttemptedValueIsInvalidAccessor((value, field) => $"'{value}' değeri '{field}' alanı için geçersiz.");
    p.SetNonPropertyAttemptedValueIsInvalidAccessor(value => $"'{value}' değeri geçersiz.");
    p.SetUnknownValueIsInvalidAccessor(field => $"'{field}' alanına gönderilen değer geçersiz.");
    p.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Gönderilen değer geçersiz.");
    p.SetValueIsInvalidAccessor(value => $"{value} değeri geçersiz.");
});

builder.Services.AddDbContext<SmartFaultDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IFaultPhotoService, FaultPhotoService>();
builder.Services.AddScoped<IOutageService, OutageService>();

// ---- SmartFault.Api istemcileri ----
// AddHttpClient: elle new HttpClient() soket tükenmesine yol açar.
builder.Services.AddHttpClient<ICategoryApi, CategoryApi>(client =>
{
    var baseUrl = builder.Configuration["Api:BaseUrl"] ?? "";

    // Sondaki '/' garanti altına alınır ki göreli "api/categories" yolu taban adrese eklensin.
    client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");

    // API ayakta değilse istek 10 saniyede bırakılır; kullanıcı dakikalarca beklemez.
    client.Timeout = TimeSpan.FromSeconds(10);
});

// Giriş SmartFault.Api üzerinden yapılıyor; aynı kalıp, aynı zaman aşımı.
builder.Services.AddHttpClient<IAuthApi, AuthApi>(client =>
{
    var baseUrl = builder.Configuration["Api:BaseUrl"] ?? "";
    client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
    client.Timeout = TimeSpan.FromSeconds(10);
});

// Planlı kesintiler — Customer'ın okuma yolu API üzerinden.
builder.Services.AddHttpClient<IOutageApi, OutageApi>(client =>
{
    var baseUrl = builder.Configuration["Api:BaseUrl"] ?? "";
    client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
    client.Timeout = TimeSpan.FromSeconds(10);
});

// Ekipler — Operations'ın "ekip ata" listesi API üzerinden.
builder.Services.AddHttpClient<ITeamApi, TeamApi>(client =>
{
    var baseUrl = builder.Configuration["Api:BaseUrl"] ?? "";
    client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
    client.Timeout = TimeSpan.FromSeconds(10);
});

// Personel & Kullanıcı Yönetimi — TeamsController'ın personel CRUD'u API
// üzerinden. Davet/token akışı (Create'teki opsiyonel login hesabı) ayrı kalır.
builder.Services.AddHttpClient<IEmployeeApi, EmployeeApi>(client =>
{
    var baseUrl = builder.Configuration["Api:BaseUrl"] ?? "";
    client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
    client.Timeout = TimeSpan.FromSeconds(10);
});

// Kullanıcı yönetimi liste/Edit/ToggleActive/Delete API üzerinden;
// Create/ResetPassword/ResendInvitation Web'de kalır.
builder.Services.AddHttpClient<IUserApi, UserApi>(client =>
{
    var baseUrl = builder.Configuration["Api:BaseUrl"] ?? "";
    client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
    client.Timeout = TimeSpan.FromSeconds(10);
});

// Sistem Kayıtları / Denetim — LogsController'ın liste+CSV export'u API
// üzerinden. Salt okunur, yazma yok.
builder.Services.AddHttpClient<ILogsApi, LogsApi>(client =>
{
    var baseUrl = builder.Configuration["Api:BaseUrl"] ?? "";
    client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
    client.Timeout = TimeSpan.FromSeconds(10);
});

// Genel Arama — SearchController API üzerinden. Salt okunur.
builder.Services.AddHttpClient<ISearchApi, SearchApi>(client =>
{
    var baseUrl = builder.Configuration["Api:BaseUrl"] ?? "";
    client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
    client.Timeout = TimeSpan.FromSeconds(10);
});

// Field'ın kendi kontrol paneli — dashboard, uygunluk, harita ve profil API üzerinden.
builder.Services.AddHttpClient<IFieldApi, FieldApi>(client =>
{
    var baseUrl = builder.Configuration["Api:BaseUrl"] ?? "";
    client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
    client.Timeout = TimeSpan.FromSeconds(10);
});

// Paylaşımlı hesap profili — Operations + Customer'ın Home/Profile/
// SaveProfile'ı API üzerinden.
builder.Services.AddHttpClient<IProfileApi, ProfileApi>(client =>
{
    var baseUrl = builder.Configuration["Api:BaseUrl"] ?? "";
    client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
    client.Timeout = TimeSpan.FromSeconds(10);
});

// Bildirim — okuma da oluşturma da SmartFault.Api üzerinden.
builder.Services.AddHttpClient<INotificationApi, NotificationApi>(client =>
{
    var baseUrl = builder.Configuration["Api:BaseUrl"] ?? "";
    client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
    client.Timeout = TimeSpan.FromSeconds(10);
});

// Arıza okuma ve yazma (Report/Edit/Resolve/AcceptAi/SubmitRating/AssignTeam) API üzerinden.
builder.Services.AddHttpClient<IFaultApi, FaultApi>(client =>
{
    var baseUrl = builder.Configuration["Api:BaseUrl"] ?? "";
    client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
    client.Timeout = TimeSpan.FromSeconds(10);
});

// İş emri okuma ve yazma uçları API üzerinden.
builder.Services.AddHttpClient<IWorkOrderApi, WorkOrderApi>(client =>
{
    var baseUrl = builder.Configuration["Api:BaseUrl"] ?? "";
    client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
    client.Timeout = TimeSpan.FromSeconds(10);
});

// Field'ın iş emri okuma ve yazma uçları API üzerinden.
builder.Services.AddHttpClient<IFieldWorkOrderApi, FieldWorkOrderApi>(client =>
{
    var baseUrl = builder.Configuration["Api:BaseUrl"] ?? "";
    client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
    client.Timeout = TimeSpan.FromSeconds(10);
});

// Operations Dashboard + Reports istatistikleri API üzerinden.
builder.Services.AddHttpClient<IReportsApi, ReportsApi>(client =>
{
    var baseUrl = builder.Configuration["Api:BaseUrl"] ?? "";
    client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
    client.Timeout = TimeSpan.FromSeconds(10);
});

// E-posta gönderimi. SMTP kimlik bilgileri appsettings'ten değil, ortam değişkeni/user-secrets'tan.
// Development dışında SMTP zorunludur: aktivasyon/sıfırlama bağlantıları loga veya ekrana düşmemeli.
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IAccountInvitationService, AccountInvitationService>();

builder.Services.Configure<EmailOptions>(
    builder.Configuration.GetSection(EmailOptions.SectionName));

var emailOptions = builder.Configuration.GetSection(EmailOptions.SectionName).Get<EmailOptions>()
    ?? new EmailOptions();

if (emailOptions.IsConfigured)
{
    builder.Services.AddScoped<IEmailSender, SmtpEmailSender>();
}
else if (builder.Environment.IsDevelopment())
{
    builder.Services.AddScoped<IEmailSender, LogOnlyEmailSender>();
}
else
{
    throw new InvalidOperationException(
        $"E-posta (SMTP) ayarlanmamış; {builder.Environment.EnvironmentName} ortamında uygulama SMTP olmadan açılmaz. " +
        "Email:Host ve Email:FromAddress değerlerini verin (ortam değişkeni: Email__Host, Email__FromAddress; " +
        "kimlik bilgileri: Email__UserName, Email__Password).");
}

// Geocoding: adres <-> koordinat çevirisi; sonuçlar bellekte önbeklenir.
// Dış servis hatası çağıranı bozmaz, servis null döner.
builder.Services.AddMemoryCache();
builder.Services.Configure<GeocodingOptions>(
    builder.Configuration.GetSection(GeocodingOptions.SectionName));
builder.Services.AddHttpClient<IGeocodingService, GeocodingService>((sp, client) =>
{
    var options = sp.GetRequiredService<IOptions<GeocodingOptions>>().Value;

    if (!string.IsNullOrWhiteSpace(options.BaseUrl))
    {
        // Sondaki '/' garanti altına alınır ki göreli "search"/"reverse" yolları
        // taban adrese doğru eklensin.
        client.BaseAddress = new Uri(options.BaseUrl.TrimEnd('/') + "/");
    }

    client.Timeout = TimeSpan.FromSeconds(Math.Clamp(options.TimeoutSeconds, 1, 30));

    // Nominatim kullanım şartı: uygulamayı tanımlayan bir User-Agent zorunlu.
    // Yapılandırmadan gelen serbest metni doğrulamadan ekliyoruz.
    client.DefaultRequestHeaders.TryAddWithoutValidation(
        "User-Agent",
        string.IsNullOrWhiteSpace(options.UserAgent) ? "SmartFault/1.0" : options.UserAgent);
});

// Fotoğraf yüklemeleri için toplam istek boyutu 30 MB ile sınırlandırılır.
builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 30 * 1024 * 1024; // 30 MB
});

// Cookie tabanlı kimlik doğrulama ayarları.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/Login";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;

        // Oturum cookie'sinin güvenlik ayarları.
        options.Cookie.HttpOnly = true;          // JavaScript cookie'ye erişemez.
        options.Cookie.SameSite = SameSiteMode.Lax;   // CSRF'e karşı ek koruma.

        // Production'da cookie sadece HTTPS üzerinden gönderilir.
        // Development'ta localhost için mevcut davranış korunur.
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;

        // Çerezdeki SecurityStamp DB'dekiyle uyuşmuyorsa oturum düşürülür.
        // DB'ye en fazla 30 dakikada bir bakılır.
        options.Events = new CookieAuthenticationEvents
        {
            OnValidatePrincipal = async context =>
            {
                var stampClaim = context.Principal?.FindFirst("SecurityStamp")?.Value;

                // Bu özellikten önce verilmiş çerezlerde damga yok — karşılaştırma
                // yapılamaz; bu oturumlar normal süreleri dolunca sona erer.
                if (string.IsNullOrEmpty(stampClaim))
                {
                    return;
                }

                const string checkedAtKey = "sf-stamp-checked";
                var now = DateTimeOffset.UtcNow;
                if (context.Properties.Items.TryGetValue(checkedAtKey, out var lastRaw)
                    && DateTimeOffset.TryParse(lastRaw, CultureInfo.InvariantCulture,
                        DateTimeStyles.RoundtripKind, out var last)
                    && now - last < TimeSpan.FromMinutes(30))
                {
                    return;
                }

                // Login'in çerez yanında sakladığı JWT burada tekrar kullanılır; token yoksa mevcut süreye güvenilir.
                var accessToken = context.Properties.GetTokenValue("access_token");
                if (string.IsNullOrEmpty(accessToken))
                {
                    return;
                }

                var authApi = context.HttpContext.RequestServices.GetRequiredService<IAuthApi>();
                var outcome = await authApi.CheckSessionAsync(accessToken, context.HttpContext.RequestAborted);

                if (outcome == SessionCheckOutcome.Invalid)
                {
                    context.RejectPrincipal();
                    await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                    return;
                }

                // Pencereyi işaretlemek tek başına çerezi güncellemez, ShouldRenew ile birlikte gerekli.
                // Aksi halde API kısa süre kesintideyken her istek 10 saniyelik zaman aşımına çarpardı.
                context.Properties.Items[checkedAtKey] = now.ToString("O", CultureInfo.InvariantCulture);
                context.ShouldRenew = true;
            }
        };
    });

// Antiforgery cookie'si de production'da sadece HTTPS üzerinden gönderilir.
builder.Services.AddAntiforgery(options =>
{
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
});

// Nginx arkasında gerçek istemci IP'sini ve HTTPS bilgisini almak için kullanılır.
// Sadece aynı makinedeki loopback adresleri güvenilir proxy olarak kabul edilir.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

    // İstemcinin sahte forwarded header göndermesini önlemek için
    // sadece güvenilen proxy adresleri kabul edilir.
    options.KnownNetworks.Clear();
    options.KnownProxies.Clear();
    options.KnownProxies.Add(IPAddress.Loopback);
    options.KnownProxies.Add(IPAddress.IPv6Loopback);
});

// Rate limiting, aşırı ve otomatik istekleri sınırlar.
// Hesap kilitleme hesabı, rate limiting ise istek kaynağını sınırlar.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    // Login: aynı kaynaktan 5 dakikada en fazla 20 deneme.
    options.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: ClientKey(context),
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 20,
            Window = TimeSpan.FromMinutes(5)
        }));

    // Parola sıfırlama / aktivasyon: aynı kaynaktan 15 dakikada en fazla 15 istek.
    options.AddPolicy("password-reset", context => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: ClientKey(context),
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 15,
            Window = TimeSpan.FromMinutes(15)
        }));

    // E-posta doğrulama bağlantısını yeniden gönderme: aynı kaynaktan 15 dakikada en fazla 5 istek.
    options.AddPolicy("email-confirmation", context => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: ClientKey(context),
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(15)
        }));

    // Guest arıza bildirimi: aynı kaynaktan 10 dakikada en fazla 5 istek.
    options.AddPolicy("guest-report", context => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: ClientKey(context),
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 5,
            Window = TimeSpan.FromMinutes(10)
        }));

    // Guest takip sorgusu: aynı kaynaktan 5 dakikada en fazla 20 istek.
    options.AddPolicy("guest-track", context => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: ClientKey(context),
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 20,
            Window = TimeSpan.FromMinutes(5)
        }));

    // Adres autocomplete: debounce'lu tuş girişi için aynı kaynaktan dakikada 60 istek.
    options.AddPolicy("geo-suggest", context => RateLimitPartition.GetFixedWindowLimiter(
        partitionKey: ClientKey(context),
        factory: _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 60,
            Window = TimeSpan.FromMinutes(1)
        }));

    options.OnRejected = async (context, cancellationToken) =>
    {
        // İstemciye tekrar deneyebileceği süre gönderilir.
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
        {
            context.HttpContext.Response.Headers.RetryAfter =
                ((int)retryAfter.TotalSeconds).ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        var logger = context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>()
            .CreateLogger("SmartFault.Web.RateLimiting");
        logger.LogWarning("Rate limit rejected {Method} {Path} from {ClientIp}.",
            context.HttpContext.Request.Method,
            context.HttpContext.Request.Path,
            context.HttpContext.Connection.RemoteIpAddress);

        // Response body burada yazılmaz; 429 için mevcut hata sayfası gösterilir.
        await Task.CompletedTask;
    };
});

// Oturum açmış kullanıcılar UserId, anonim kullanıcılar IP ile sınırlandırılır.
// Böylece aynı IP'deki farklı kullanıcılar birbirinin limitini paylaşmaz.
static string ClientKey(HttpContext context)
    => context.User.Identity?.IsAuthenticated == true
        ? "user:" + (context.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "?")
        : "ip:" + (context.Connection.RemoteIpAddress?.ToString() ?? "unknown");

var app = builder.Build();

// Hangi e-posta göndericinin seçildiği açılışta görünsün; sunucu/parola yazılmaz.
app.Logger.LogInformation("E-posta gönderici: {EmailSender}",
    emailOptions.IsConfigured ? nameof(SmtpEmailSender) : nameof(LogOnlyEmailSender));

// Production'da Nginx'ten gelen gerçek IP ve HTTPS bilgisi işlenir.
// Development ortamında forwarded header'lar kullanılmaz.
if (!app.Environment.IsDevelopment())
{
    app.UseForwardedHeaders();
}

if (!app.Environment.IsDevelopment())
{
    // Production'daki beklenmeyen hatalar /Home/Error sayfasına yönlendirilir.
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// 404 gibi durum kodları için özel hata sayfası gösterilir.
// URL değişmez ve gerçek HTTP durum kodu korunur.
app.UseStatusCodePagesWithReExecute("/Home/HttpStatus", "?code={0}");

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

// Güvenlik başlıkları. CSP: haritanın dış kaynakları beyaz listede; satır içi script
// yalnızca istek başına üretilen nonce ile çalışır.
app.Use(async (context, next) =>
{
    // base64url (+ -> -, / -> _, dolgu yok): hem CSP nonce grameri hem HTML attribute
    // için güvenli; Razor'ın attribute kodlaması nonce'u değiştirmez, header ile birebir eşleşir.
    var nonceBytes = System.Security.Cryptography.RandomNumberGenerator.GetBytes(16);
    var nonce = Convert.ToBase64String(nonceBytes)
        .Replace('+', '-').Replace('/', '_').TrimEnd('=');
    context.Items["csp-nonce"] = nonce;

    var headers = context.Response.Headers;
    headers["Content-Security-Policy"] =
        "default-src 'self'; " +
        $"script-src 'self' https://cdn.jsdelivr.net 'nonce-{nonce}'; " +
        "style-src 'self' 'unsafe-inline' https://cdn.jsdelivr.net https://fonts.googleapis.com; " +
        "font-src 'self' https://fonts.gstatic.com https://cdn.jsdelivr.net; " +
        // images.unsplash.com: Login/Register marka panelindeki dekoratif fotoğraf
        // (haritadan önce de vardı). İleride self-host edilirse bu kaynak kaldırılabilir.
        "img-src 'self' data: https://tile.openstreetmap.org https://images.unsplash.com; " +
        "connect-src 'self'; " +
        "frame-ancestors 'self'; " +
        "form-action 'self'; " +
        "base-uri 'self'; " +
        "object-src 'none'";
    headers["X-Content-Type-Options"] = "nosniff";
    headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
    headers["X-Frame-Options"] = "SAMEORIGIN";

    await next();
});

app.UseAuthentication();   // <-- UseAuthorization'dan ÖNCE olmalı
app.UseAuthorization();

// Rate limiting, endpoint ve kullanıcı bilgileri belirlendikten sonra çalışır.
app.UseRateLimiter();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}");

// Otomatik seed/migration yok; veritabanı boş olsa da sayfalar hata vermeden açılmalı.


app.Run();