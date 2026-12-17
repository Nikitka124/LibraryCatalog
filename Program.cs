using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Unicode;
using Microsoft.Extensions.WebEncoders;
using LibraryCatalog.Data;
using LibraryCatalog.Models;
using LibraryCatalog.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);       // будівник: конфігурація, журнал, контейнер сервісів

// ---------- Сервіси ----------

// Контекст бази даних (Scoped – один екземпляр на HTTP-запит); рядок підключення з appsettings.json
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Параметри бібліотеки (шаблон Options) з перевіркою під час запуску
builder.Services.AddOptions<LibraryOptions>()
    .Bind(builder.Configuration.GetSection(LibraryOptions.SectionName))
    .ValidateDataAnnotations()
    .ValidateOnStart();

// Сервісний шар (впровадження залежностей): Scoped, бо сервіси використовують Scoped-контекст
builder.Services.AddScoped<IAuthorService, AuthorService>();
builder.Services.AddScoped<IBookService, BookService>();
builder.Services.AddScoped<IReservationService, ReservationService>();

// ASP.NET Core Identity: користувачі й ролі зберігаються в тій самій базі
builder.Services.AddIdentity<IdentityUser, IdentityRole>(options =>
    {
        options.Password.RequiredLength = 6;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequireUppercase = false;
        options.User.RequireUniqueEmail = true;
        options.Lockout.MaxFailedAccessAttempts = 5;               // блокування після 5 невдалих спроб
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddErrorDescriber<UkrainianIdentityErrorDescriber>()
    .AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.LogoutPath = "/Account/Logout";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Cookie.HttpOnly = true;
    options.SlidingExpiration = true;
});

// Політика доступу: змінювати каталог, видавати книги й керувати бронюваннями може лише адміністратор
builder.Services.AddAuthorizationBuilder()
    .AddPolicy("AdminOnly", p => p.RequireRole(IdentitySeeder.AdminRole));

builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizePage("/Books/Create", "AdminOnly");
    options.Conventions.AuthorizePage("/Books/Edit", "AdminOnly");
    options.Conventions.AuthorizePage("/Books/Delete", "AdminOnly");
    options.Conventions.AuthorizePage("/Authors/Create", "AdminOnly");
    options.Conventions.AuthorizePage("/Authors/Edit", "AdminOnly");
    options.Conventions.AuthorizePage("/Authors/Delete", "AdminOnly");
    options.Conventions.AuthorizePage("/Reservations/Index", "AdminOnly");   // видача й зняття бронювань – лише Admin
    options.Conventions.AuthorizePage("/Reservations/My");                   // власні бронювання – будь-який вхід
})
.AddMvcOptions(options =>
{
    // Стандартні повідомлення прив'язки моделі українською (день 5)
    var p = options.ModelBindingMessageProvider;
    p.SetValueMustBeANumberAccessor(name => $"Поле «{name}» має містити число.");
    p.SetAttemptedValueIsInvalidAccessor((value, name) => $"Значення «{value}» недопустиме для поля «{name}».");
    p.SetValueMustNotBeNullAccessor(name => $"Поле «{name}» обов'язкове.");
    p.SetMissingBindRequiredValueAccessor(name => $"Не передано значення поля «{name}».");
    p.SetValueIsInvalidAccessor(value => $"Значення «{value}» недопустиме.");
    p.SetUnknownValueIsInvalidAccessor(name => $"Недопустиме значення поля «{name}».");
    p.SetNonPropertyAttemptedValueIsInvalidAccessor(value => $"Значення «{value}» недопустиме.");
    p.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Недопустиме значення.");
    p.SetNonPropertyValueMustBeANumberAccessor(() => "Значення має бути числом.");
    p.SetMissingKeyOrValueAccessor(() => "Потрібно вказати значення.");
    p.SetMissingRequestBodyRequiredValueAccessor(() => "Тіло запиту порожнє.");
});

// Кирилиця в HTML виводиться без числових посилань (&#x...;); символи < > & " усе одно кодуються
builder.Services.Configure<WebEncoderOptions>(o =>
    o.TextEncoderSettings = new TextEncoderSettings(UnicodeRanges.All));

var app = builder.Build();                                     // далі – конвеєр middleware

// ---------- Конвеєр обробки запитів ----------

// Власний middleware: метод, шлях, код стану й час обробки кожного запиту (день 2)
app.Use(async (context, next) =>
{
    var sw = System.Diagnostics.Stopwatch.StartNew();
    try
    {
        await next(context);
    }
    finally
    {
        app.Logger.LogInformation("{Method} {Path}{Query} -> {Status} ({Ms} мс)",
            context.Request.Method, context.Request.Path, context.Request.QueryString,
            context.Response.StatusCode, sw.ElapsedMilliseconds);
    }
});

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");                         // сторінка помилок у Production
    app.UseHsts();                                             // заголовок HSTS
}

// Сторінки 404 / 403 тощо українською (повторне виконання конвеєра для /Status/{code})
app.UseStatusCodePagesWithReExecute("/Status/{0}");

// Інваріантна культура: десяткова крапка однакова для jQuery Validation і сервера (день 5),
// дати виводяться явним форматом dd.MM.yyyy
var invariant = CultureInfo.InvariantCulture;
app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(invariant),
    SupportedCultures = new[] { invariant },
    SupportedUICultures = new[] { invariant }
});

app.UseHttpsRedirection();                                     // HTTP -> HTTPS (307)
app.UseRouting();                                              // визначення кінцевої точки
app.UseAuthentication();                                       // хто користувач (cookie Identity)
app.UseAuthorization();                                        // чи має він доступ

app.MapStaticAssets();                                         // статичні файли з wwwroot
app.MapRazorPages().WithStaticAssets();                        // маршрути сторінок Razor
app.MapGet("/ping", () => $"pong {DateTime.Now:HH:mm:ss}");    // кінцева точка без сторінки

// Застосування міграцій і створення ролей/облікових записів під час запуску
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var db = services.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
    await IdentitySeeder.SeedAsync(services, app.Configuration, app.Logger);
}

app.Run();                                                     // запуск сервера Kestrel
