using Ketemu.Data;
using Ketemu.Data.Repositories;
using Ketemu.Models;
using Ketemu.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

// "dotnet run -- generate-key" prints a new value for DATAPROTECTION_KEY and exits.
if (args.Contains("generate-key"))
{
    Console.WriteLine(DataProtectionKeys.Generate());
    return;
}

var builder = WebApplication.CreateBuilder(args);

// Hosting platforms pass the port in PORT.
var port = Environment.GetEnvironmentVariable("PORT");
if (!string.IsNullOrEmpty(port))
{
    builder.WebHost.UseUrls($"http://0.0.0.0:{port}");
}

// Data access: one NpgsqlDataSource (connection pool) shared by all repositories.
builder.Services.AddSingleton(_ => Db.Create(builder.Configuration["DATABASE_URL"]));
builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddSingleton<DbInitializer>();
builder.Services.AddScoped<UserRepository>();
builder.Services.AddScoped<NotificationRepository>();
builder.Services.AddScoped<ItemRepository>();
builder.Services.AddScoped<CategoryRepository>();
builder.Services.AddScoped<LocationRepository>();
builder.Services.AddScoped<PhotoRepository>();
builder.Services.AddScoped<ClaimRepository>();
builder.Services.AddScoped<CommentRepository>();
builder.Services.AddScoped<WatchlistRepository>();
builder.Services.AddScoped<AccountService>();
builder.Services.AddScoped<ItemService>();
builder.Services.AddScoped<ClaimService>();
builder.Services.AddScoped<CommentService>();
builder.Services.AddScoped<ItemPageBuilder>();

// Fixed key for cookies and antiforgery tokens, so they stay valid after the server restarts.
DataProtectionKeys.Configure(builder.Services, builder.Configuration[DataProtectionKeys.EnvName]);

// Login with a cookie that holds the user id, first name and role.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.Cookie.Name = "ketemu.auth";
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Lax;
        o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        o.LoginPath = "/login";
        o.ReturnUrlParameter = "next";
        // Same as the session timeout of the Quiz 2 version: 120 minutes, renewed while the user is active.
        o.ExpireTimeSpan = TimeSpan.FromMinutes(120);
        o.SlidingExpiration = true;
        o.Events.OnValidatePrincipal = AccountService.ValidateCookieAsync;
        // Show the 403 page instead of redirecting.
        o.Events.OnRedirectToAccessDenied = ctx =>
        {
            ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddAntiforgery(o =>
{
    o.Cookie.Name = "ketemu.af";
    o.FormFieldName = "_csrf";
});
builder.Services.AddControllersWithViews(o =>
{
    // Every POST must carry the antiforgery token.
    o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
    // Ownership and status rules from the services become a 403 page or an error message.
    o.Filters.Add<ServiceExceptionFilter>();
});

builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    o.KnownNetworks.Clear();
    o.KnownProxies.Clear();
});

var app = builder.Build();

await app.Services.GetRequiredService<DbInitializer>().RunAsync();

app.UseForwardedHeaders();
if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
}
else
{
    app.UseExceptionHandler("/error/500");
}
app.UseStatusCodePagesWithReExecute("/error/{0}");

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
