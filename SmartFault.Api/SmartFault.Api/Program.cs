using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using SmartFault.Api.Data;
using SmartFault.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

// ---- Swagger ----
// Güvenlik tanımı olmadan Swagger UI'dan token'lı istek atılamaz.
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "SmartFault API", Version = "v1" });

    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "JWT'yi bassiz yapistirin — 'Bearer ' oneki otomatik eklenir."
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

// ---- Veritabanı ----
builder.Services.AddDbContext<SmartFaultDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")));

// ---- Kimlik doğrulama (JWT) ----
// İmzalama anahtarı user-secrets/ortam değişkeninde tutulur; eksikse uygulama açılışta durur.
var jwtKey = builder.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey) || Encoding.UTF8.GetByteCount(jwtKey) < 32)
{
    throw new InvalidOperationException(
        "Jwt:Key tanimli degil veya cok kisa (en az 32 bayt gerekir). " +
        "Ayarlamak icin: dotnet user-secrets set \"Jwt:Key\" \"<rastgele-uzun-deger>\" " +
        "veya Jwt__Key ortam degiskenini kullanin.");
}

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            // Token'ı kim üretti / kim için üretildi.
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],

            // İmza doğru mu — token içeriği değiştirilmiş mi.
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),

            // Süresi dolmuş mu. Varsayılan 5 dakikalık tolerans sıfırlanıyor.
            ValidateLifetime = true,
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

// ---- Uygulama servisleri ----
builder.Services.AddScoped<ITokenService, TokenService>();
builder.Services.AddScoped<IAuditService, AuditService>();
builder.Services.AddScoped<INotificationService, NotificationService>();
builder.Services.AddScoped<IEmployeeWorkloadService, EmployeeWorkloadService>();
builder.Services.AddScoped<IWorkOrderAssignmentService, WorkOrderAssignmentService>();
// Hesap aktivasyonu/parola sıfırlama token altyapısı.
builder.Services.AddScoped<IAccountTokenService, AccountTokenService>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// HTTPS yönlendirme yok: bu iç API yalnızca SmartFault.Web tarafından, aynı makinede
// loopback HTTP ile çağrılır; tarayıcıya bakan HTTPS zorlaması Web'de / IIS binding'inde.

// Sıra önemli: önce Authentication, sonra Authorization. Tersi hep 401 döndürür.
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
