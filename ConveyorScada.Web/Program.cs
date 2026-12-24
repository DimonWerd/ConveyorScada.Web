using ConveyorScada.Web.Data;
using ConveyorScada.Web.Security;
using ConveyorScada.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ConveyorScada.Web.Notifications;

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
.AddRoles<IdentityRole>()   // ролі: таблиці AspNetRoles і AspNetUserRoles, служба RoleManager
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

    // матриця прав -> політики (RequireRole з кількома ролями означає "будь-яка з перелічених")
    options.AddPolicy("CanSaveReadings", policy =>
    {
        policy.RequireRole(AppRoles.Operator, AppRoles.Technician, AppRoles.Admin);
    });
    options.AddPolicy("CanConfigure", policy =>
    {
        policy.RequireRole(AppRoles.Technician, AppRoles.Admin);
    });
});

// зміни ролей набувають чинності не пізніше ніж за хвилину:
// раз на хвилину Identity звіряє штамп безпеки в cookie зі значенням у базі
builder.Services.Configure<SecurityStampValidatorOptions>(options =>
{
    options.ValidationInterval = TimeSpan.FromMinutes(1);
});

builder.Services.AddSingleton<LiveValuesCache>();
builder.Services.AddSingleton<ActuatorStateCache>();   // стани виконавчих механізмів
builder.Services.AddSingleton<AlarmSettingsService>();   // пороги тривоги (змінює Technician)
builder.Services.Configure<TelegramOptions>(
    builder.Configuration.GetSection("Telegram"));
builder.Services.AddHttpClient();
builder.Services.AddSingleton<INotificationChannel, TelegramChannel>();
builder.Services.AddSingleton<INotificationChannel, LogChannel>();
builder.Services.AddSingleton<NotificationService>();
builder.Services.AddSingleton<AlarmMonitor>();
builder.Services.AddSingleton<MqttCommandPublisher>();
builder.Services.AddHostedService<MqttListener>();   // підписник: MQTT -> кеш -> сторінка

var app = builder.Build();

// ролі та перший адміністратор створюються під час запуску
using (IServiceScope scope = app.Services.CreateScope())
{
    await IdentitySeeder.SeedAsync(scope.ServiceProvider);
}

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
