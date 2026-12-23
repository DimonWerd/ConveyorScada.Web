using ConveyorScada.Web.Data;
using ConveyorScada.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("Не знайдено рядок підключення 'DefaultConnection'.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));

// ASP.NET Core Identity: реєстрація, вхід, cookie автентифікації
builder.Services.AddDefaultIdentity<IdentityUser>(options =>
{
    options.SignIn.RequireConfirmedAccount = false;   // поштового сервера немає

    // Вимоги до пароля
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;

    // Блокування: 3 невдалі спроби -> 5 хвилин
    options.Lockout.MaxFailedAccessAttempts = 3;
    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    options.Lockout.AllowedForNewUsers = true;
})
.AddEntityFrameworkStores<ApplicationDbContext>();

// Cookie сеансу: 20 хвилин бездіяльності, активність подовжує сеанс
builder.Services.ConfigureApplicationCookie(options =>
{
    options.Cookie.Name = "ConveyorScada.Auth";
    options.Cookie.HttpOnly = true;                  // JavaScript не може прочитати cookie
    options.ExpireTimeSpan = TimeSpan.FromMinutes(20);
    options.SlidingExpiration = true;                // активність користувача продовжує сеанс
    options.LoginPath = "/Identity/Account/Login";
    options.AccessDeniedPath = "/Identity/Account/AccessDenied";
});

builder.Services.AddControllersWithViews();
builder.Services.Configure<Microsoft.AspNetCore.Mvc.RazorPages.RazorPagesOptions>(options =>
{
    options.Conventions.AllowAnonymousToAreaPage("Identity", "/Account/Login");
    options.Conventions.AllowAnonymousToAreaPage("Identity", "/Account/Register");
});
builder.Services.AddRazorPages();   // сторінки Identity (Login, Register, ...)

builder.Services.AddAuthorization(options =>
{
    // "закрито за замовчуванням": кінцеві точки без власних правил вимагають входу
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();

    // іменована політика: зараз теж вимагає лише входу, умови можна змінити окремо від контролера
    options.AddPolicy("CanReadSavings", policy =>
    {
        policy.RequireAuthenticatedUser();
    });
});

builder.Services.AddSingleton<LiveValuesCache>();
builder.Services.AddHostedService<MqttListener>();   // підписник: MQTT -> кеш -> сторінка

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseStaticFiles();   // віддає wwwroot (css, js) - раніше за авторизацію, тому файли доступні без входу

app.UseRouting();
app.UseAuthentication();   // хто звернувся (за cookie Identity)
app.UseAuthorization();    // чи має він доступ до цієї дії

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");
app.MapRazorPages();

app.Run();
