using System.Globalization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;
using VeterinerKlinik.Services;

// Sayilarda ondalik ayirici olarak nokta (.) kullanilsin.
// Bilgisayar Turkce oldugunda "12.5" kilo "125" olarak okunabiliyordu; tarayicidaki
// number input ve jQuery validation da nokta kullandigi icin sabit (invariant) kultur sectik.
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews(options =>
{
    // Model binding'in hazir (Ingilizce) hata mesajlarini Turkce yapiyoruz.
    // Ornek: Kilo alanina "abc" yazilirsa bu mesajlar gosterilir.
    options.ModelBindingMessageProvider.SetValueMustBeANumberAccessor(alan => $"{alan} alanına sayı girilmelidir.");
    options.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor((deger, alan) => $"'{deger}' değeri {alan} için geçerli değil.");
    options.ModelBindingMessageProvider.SetValueMustNotBeNullAccessor(alan => $"{alan} zorunludur.");
});

// Veritabani baglantisi: SQLite kullaniyoruz, baglanti dizesi appsettings.json'dan okunur.
// SQLite dosya tabanli oldugu icin baglanti dizesinde parola yoktur.
// Parola gerektiren bir veritabani kullanilsaydi, parola depoya konmaz;
// "dotnet user-secrets set ConnectionStrings:DefaultConnection ..." ile saklanirdi.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// ASP.NET Core Identity: kullanici ve rol yonetimi.
// Kullanici sinifi olarak kendi Kullanici sinifimizi, rol olarak hazir IdentityRole'u kullaniyoruz.
builder.Services.AddIdentity<Kullanici, IdentityRole>(options =>
{
    // Odevde admin sifresi "sau" olarak istendi (3 karakter, rakam/buyuk harf/sembol yok).
    // Identity varsayilan olarak en az 6 karakter, rakam, buyuk harf ve sembol ister;
    // bu sifre kabul edilsin diye kurallari gevsettik.
    // Gercek bir uygulamada bu kurallar gevsetilmemelidir.
    options.Password.RequiredLength = 3;
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;
    options.Password.RequiredUniqueChars = 1;

    // Ayni e-posta ile iki kez kayit olunamasin.
    options.User.RequireUniqueEmail = true;
})
    .AddEntityFrameworkStores<AppDbContext>()   // Kullanicilar ve roller bizim veritabanimizda saklanir
    .AddDefaultTokenProviders();

// Giris yapmamis kullanici korumali bir sayfaya girerse Giris sayfasina,
// yetkisi olmayan bir sayfaya girerse ErisimEngellendi sayfasina yonlendirilir.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Hesap/Giris";
    options.AccessDeniedPath = "/Hesap/ErisimEngellendi";

    // REST API isteklerinde giris sayfasina yonlendirme (302) yerine
    // dogru HTTP durum kodunu donduruyoruz: giris yok -> 401, yetki yok -> 403.
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        }
        else
        {
            context.Response.Redirect(context.RedirectUri);
        }
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
        }
        else
        {
            context.Response.Redirect(context.RedirectUri);
        }
        return Task.CompletedTask;
    };
});

// ---------------- BEARER TOKEN (MCP ve API icin) ----------------
// MVC sayfalari tarayicida cookie ile calisir (AddIdentity bunu varsayilan sema yapar).
// Claude Desktop / MCP Inspector gibi programlar cookie tutmaz; her istekte
// "Authorization: Bearer <token>" basligi gonderir. Identity'nin dahili bearer token
// destegini ikinci bir sema olarak ekliyoruz. Varsayilan sema degismedigi icin
// MVC sayfalari eskisi gibi cookie ile calismaya devam eder.
builder.Services.AddAuthentication()
    .AddBearerToken(IdentityConstants.BearerScheme);

// MCP ucu icin politika: SADECE bearer token ile giris yapmis kullanici erisebilir.
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("McpPolitikasi", policy => policy
        .AddAuthenticationSchemes(IdentityConstants.BearerScheme)
        .RequireAuthenticatedUser());
});

// MCP araclari giris yapan kullaniciyi HttpContext uzerinden bulur.
builder.Services.AddHttpContextAccessor();

// ---------------- MCP SUNUCUSU ----------------
// AddMcpServer: MCP sunucusunu ekler.
// WithHttpTransport: HTTP uzerinden calisir (Stateless: her istek bagimsiz, token her istekte kontrol edilir).
// WithToolsFromAssembly: projedeki [McpServerToolType] siniflarini bulup araclari otomatik kaydeder.
builder.Services.AddMcpServer()
    .WithHttpTransport(options => options.Stateless = true)
    .WithToolsFromAssembly();

// Is kurallarini iceren servislerimiz. Scoped: her HTTP istegi icin bir tane olusturulur
// (AppDbContext de scoped oldugu icin ayni omurde olmalari gerekir).
builder.Services.AddScoped<AsiServisi>();
builder.Services.AddScoped<RandevuServisi>();
builder.Services.AddScoped<RaporServisi>();

var app = builder.Build();

// Uygulama acilirken: bekleyen migration'lari uygula ve ornek verileri ekle (seed).
// Boylece projeyi indiren biri sadece "dotnet run" ile calistirabilir.
using (var scope = app.Services.CreateScope())
{
    await SeedData.OlusturAsync(scope.ServiceProvider);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

// Calisma sirasinda yuklenen dosyalarin (wwwroot/uploads altindaki hayvan fotograflari)
// sunulabilmesi icin. MapStaticAssets sadece derleme aninda var olan dosyalari bilir.
app.UseStaticFiles();

app.UseRouting();

// Once kimlik dogrulama (kim?), sonra yetkilendirme (izni var mi?). Sira onemlidir.
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

// Admin paneli bir "Area" icinde: /Admin/Hizmet/Index gibi adresler bu kurala uyar.
// Area rotasi, varsayilan rotadan once tanimlanmalidir.
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

// MCP ucu: /mcp adresinde yayinlanir ve McpPolitikasi ile korunur (token yoksa 401).
app.MapMcp("/mcp").RequireAuthorization("McpPolitikasi");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
