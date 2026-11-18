using BudgetPortal.Web.Data;
using BudgetPortal.Web.Data.Entities;
using BudgetPortal.Web.Infrastructure;
using BudgetPortal.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ── Database ──────────────────────────────────────────────
// Asli use: SQL Server. "DatabaseProvider": "Sqlite" sirf bina SQL Server ke jaldi demo dekhne ke liye.
var provider = builder.Configuration["DatabaseProvider"] ?? "SqlServer";
var connStr = builder.Configuration.GetConnectionString("DefaultConnection")
              ?? throw new InvalidOperationException("ConnectionStrings:DefaultConnection appsettings.json mein nahi hai.");

builder.Services.AddHttpContextAccessor();
builder.Services.AddDbContext<AppDbContext>(o =>
{
    if (provider.Equals("Sqlite", StringComparison.OrdinalIgnoreCase))
    {
        // Fresh clone mein App_Data folder nahi hota - SQLite file ke liye bana do.
        var dataSource = new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder(connStr).DataSource;
        var dir = Path.GetDirectoryName(Path.GetFullPath(dataSource, builder.Environment.ContentRootPath));
        if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
        o.UseSqlite(connStr);
    }
    else o.UseSqlServer(connStr, s => s.EnableRetryOnFailure());
});

// ── Login (ASP.NET Core Identity) ─────────────────────────
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(o =>
    {
        o.Password.RequiredLength = 8;
        o.Password.RequireDigit = true;
        o.Password.RequireUppercase = true;
        o.Password.RequireNonAlphanumeric = true;
        o.Lockout.MaxFailedAccessAttempts = 5;
        o.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        o.User.RequireUniqueEmail = false;
    })
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders()
    .AddClaimsPrincipalFactory<AppClaimsFactory>();

builder.Services.ConfigureApplicationCookie(o =>
{
    o.LoginPath = "/Account/Login";
    o.AccessDeniedPath = "/Account/AccessDenied";
    o.ExpireTimeSpan = TimeSpan.FromHours(8);
    o.SlidingExpiration = true;
    o.Cookie.Name = "UPHBP.Auth";
    o.Cookie.HttpOnly = true;
});

builder.Services.AddControllersWithViews(o =>
{
    // Har POST form par CSRF token zaroori.
    o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    // Bina login koi page nahi (Login page par [AllowAnonymous] hai).
    o.Filters.Add(new Microsoft.AspNetCore.Mvc.Authorization.AuthorizeFilter());
});

builder.Services.AddScoped<ReportService>();
builder.Services.AddScoped<ExcelService>();
builder.Services.AddScoped<LookupService>();
builder.Services.AddScoped<MonthlyReturnService>();

// Sanction letter ki PDF (scan 3-4 MB) upload ke liye.
builder.Services.Configure<Microsoft.AspNetCore.Http.Features.FormOptions>(o => o.MultipartBodyLengthLimit = 25 * 1024 * 1024);

var app = builder.Build();

// ── Database banao / update karo + default data ───────────
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var log = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    if (db.Database.IsSqlite()) await db.Database.EnsureCreatedAsync();
    else await db.Database.MigrateAsync();
    await DbSeeder.SeedAsync(scope.ServiceProvider, app.Configuration, log);
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(name: "default", pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
