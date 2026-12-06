using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinik.Data;
using VeterinerKlinik.Models;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews();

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
});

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
app.UseRouting();

// Once kimlik dogrulama (kim?), sonra yetkilendirme (izni var mi?). Sira onemlidir.
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
