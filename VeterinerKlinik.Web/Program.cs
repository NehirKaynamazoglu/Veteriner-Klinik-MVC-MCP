using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using System.Text.Json.Serialization;
using VeterinerKlinik.Web.Data;
using VeterinerKlinik.Web.Models.Entities;
using VeterinerKlinik.Web.Models.Enums;
using VeterinerKlinik.Web.Services;
using VeterinerKlinik.Web.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);

// Uygulamada kullanılacak sayfa/API özelliklerini ve servisleri Build çağrısından önce kaydediyoruz.
// Scoped kayıtlar her web isteği için ayrı bir servis örneği sağlar; veritabanı bağlantısı da burada hazırlanır.
builder.Services.AddControllersWithViews()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();
builder.Services.AddMcpServer()
    .WithHttpTransport(options => options.Stateless = true)
    .WithToolsFromAssembly();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IApiSorguServisi, ApiSorguServisi>();
builder.Services.AddScoped<IKullaniciVeriErisimiServisi, KullaniciVeriErisimiServisi>();
builder.Services.AddScoped<IKlinikServisi, KlinikServisi>();
builder.Services.AddScoped<IHizmetServisi, HizmetServisi>();
builder.Services.AddScoped<IVeterinerServisi, VeterinerServisi>();
builder.Services.AddScoped<IRandevuKurallariServisi, RandevuKurallariServisi>();
builder.Services.AddScoped<IKullaniciYonetimServisi, KullaniciYonetimServisi>();
builder.Services.AddScoped<IEvcilHayvanServisi, EvcilHayvanServisi>();
builder.Services.AddScoped<IRandevuServisi, RandevuServisi>();
builder.Services.AddScoped<IRaporServisi, RaporServisi>();
builder.Services.AddScoped<IVeterinerHizmetTalepServisi, VeterinerHizmetTalepServisi>();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Connection string 'DefaultConnection' bulunamadı.");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(connectionString));

builder.Services
    .AddIdentity<UygulamaKullanicisi, IdentityRole>(options =>
    {
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = false;
        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders()
    .AddErrorDescriber<TurkishIdentityErrorDescriber>();

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("McpAuthenticatedRoles", policy =>
        policy.RequireRole(KullaniciRolleri.Admin, KullaniciRolleri.Veteriner, KullaniciRolleri.Uye));
});

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Hesap/Giris";
    options.AccessDeniedPath = "/Hesap/ErisimEngellendi";
    options.LogoutPath = "/Hesap/Cikis";
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api")
            || context.Request.Path.StartsWithSegments("/mcp"))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }

        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api")
            || context.Request.Path.StartsWithSegments("/mcp"))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }

        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

var app = builder.Build();

// Middleware'lerin sırası önemli: önce güvenli bağlantı ve statik dosyalar, sonra adres çözümü,
// ardından giriş/yetki kontrolleri çalışır.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseWhen(
    context => !context.Request.Path.StartsWithSegments("/api")
        && !context.Request.Path.StartsWithSegments("/mcp"),
    branch => branch.UseStatusCodePagesWithReExecute("/Home/SayfaBulunamadi"));
app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapMcp("/mcp").RequireAuthorization("McpAuthenticatedRoles");
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

using (var scope = app.Services.CreateScope())
{
    // Uygulama açılırken örnek başlangıç verilerini ekleyebilmek için ayrı bir servis kapsamı açıyoruz.
    await SeedVerisi.InitializeAsync(scope.ServiceProvider);
}

app.Run();
