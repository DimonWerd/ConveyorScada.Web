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
        options.SignIn.RequireConfirmedAccount = false)   // без підтвердження email, щоб можна було увійти одразу
    .AddEntityFrameworkStores<ApplicationDbContext>();

builder.Services.AddControllersWithViews();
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
