using System.Globalization;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using StrideLabShop.Data;
using StrideLabShop.Services;

// Always format prices and dates the same way (₪1,234.50), whatever the computer's region settings are.
// en-US keeps the decimal point and English dates; only the currency symbol is changed to shekels.
var culture = new CultureInfo("en-US");
culture.NumberFormat.CurrencySymbol = "₪";
CultureInfo.DefaultThreadCurrentCulture = culture;

var builder = WebApplication.CreateBuilder(args);

// ---------- Services (dependency injection container) ----------

builder.Services.AddControllersWithViews();

// Database: one AppDbContext instance per HTTP request, backed by a SQLite file.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// Session: data is kept in server memory; the browser only holds a session-id cookie.
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(1);
    options.Cookie.HttpOnly = true;    // JavaScript cannot read the cookie
    options.Cookie.IsEssential = true; // sent even without a cookie-consent banner
});

// Shopping cart logic. IHttpContextAccessor gives the service access to the session and the current user.
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<CartService>();

// AI assistant. After 15 seconds without a reply it falls back to the local catalog search.
builder.Services.AddScoped<AiAssistantService>();
builder.Services.AddHttpClient("AiAssistant", client => client.Timeout = TimeSpan.FromSeconds(15));

// Authentication: after login, the user's claims (id, name, email, role) are stored in an encrypted cookie.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";               // guests are sent here
        options.AccessDeniedPath = "/Account/AccessDenied"; // logged in, but wrong role
        options.Cookie.HttpOnly = true;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.ExpireTimeSpan = TimeSpan.FromHours(2);
    });

var app = builder.Build();

// ---------- Create and seed the database on startup ----------

// AppDbContext is a scoped service, so outside of a request we need to create a scope ourselves.
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    DbInitializer.Initialize(context);
}

// ---------- HTTP request pipeline (order matters) ----------

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

// Serves images uploaded by the admin while the app is running
// (MapStaticAssets below only knows the files that existed when the app was built).
app.UseStaticFiles();

app.UseSession();
app.UseAuthentication(); // who is the user? (reads the login cookie)
app.UseAuthorization();  // is this user allowed here? (checks [Authorize])

// Serves the files in wwwroot (css, js, images).
app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
