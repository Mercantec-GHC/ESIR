using System.Text.Json;
using System.Text.Json.Serialization;
using ESIR.Web.Components;
using ESIR.Web.Components.Account;
using ESIR.Web.Data;
using ESIR.Web.Data.Entities;
using ESIR.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.AddControllers()
	.AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(
		new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));
builder.Services.AddOpenApi();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<RobotStore>();
// Resume and Stop for the shared robot: a control password (Site__ControlPassword) on top of a normal login.
builder.Services.AddSingleton<ControlGate>();
builder.Services.AddSingleton<RobotControlService>();
var connectionString = builder.Configuration.GetConnectionString("Default");
if (string.IsNullOrWhiteSpace(connectionString))
	throw new InvalidOperationException(
		"ConnectionStrings:Default is not set. Locally: set it with dotnet user-secrets (see README). In Docker: set POSTGRES_PASSWORD in .env.");
builder.Services.AddDbContext<EsirDbContext>(o =>
	o.UseNpgsql(builder.Configuration.GetConnectionString("Default"),
		npgsql => npgsql.EnableRetryOnFailure()));

// User accounts: ASP.NET Core Identity. Its built-in password hasher stores only salted one-way hashes
// (never the password), and its UserManager creates, saves and checks accounts in the database above.
// People log in with a normal Identity cookie (no JWT, no custom authentication state).
// The robot API does not use this: robots keep using the X-Device-Key header.
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
builder.Services.AddAuthorization();
builder.Services.AddIdentityCore<ApplicationUser>(options =>
	{
		options.User.RequireUniqueEmail = true;

		options.Password.RequiredLength = 8;
		options.Password.RequireDigit = true;
		options.Password.RequireLowercase = true;
		options.Password.RequireUppercase = false;
		options.Password.RequireNonAlphanumeric = false;

		// Five wrong passwords lock that one account for five minutes.
		options.Lockout.AllowedForNewUsers = true;
		options.Lockout.MaxFailedAccessAttempts = 5;
		options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
	})
	.AddEntityFrameworkStores<EsirDbContext>()
	.AddSignInManager()
	.AddClaimsPrincipalFactory<DisplayNameClaimsFactory>();

builder.Services.ConfigureApplicationCookie(options =>
{
	options.LoginPath = "/account/login";
	options.AccessDeniedPath = "/account/access-denied";
	options.Cookie.Name = ".ESIR.Auth";
	options.Cookie.HttpOnly = true;
	options.Cookie.SameSite = SameSiteMode.Lax;
	// Behind Cloudflare and Traefik the app itself only sees http, so in production the cookie is always marked Secure
	// (the browser only ever reaches the site over https). On local http (dotnet run) it must follow the request, or it would never be stored.
	options.Cookie.SecurePolicy = builder.Environment.IsDevelopment() ? CookieSecurePolicy.SameAsRequest : CookieSecurePolicy.Always;
	options.ExpireTimeSpan = TimeSpan.FromHours(8);
	options.SlidingExpiration = true;
});
// Check the security stamp every minute, so a changed password ends the old logins quickly.
builder.Services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.FromMinutes(1));

builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
	scope.ServiceProvider.GetRequiredService<EsirDbContext>().Database.Migrate();
}

// The order matters: who you are, then what you may do, then anti-forgery.
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

// Swagger: OpenAPI document at /openapi/v1.json, UI at /swagger (all environments)
app.MapOpenApi();
app.UseSwaggerUI(o => o.SwaggerEndpoint("/openapi/v1.json", "ESIR API v1"));

app.MapStaticAssets();

// Health check for Docker and Dokploy
app.MapGet("/healthz", () => Results.Text("ok"));

// MVC controllers (e.g. Api/Controllers/*Controller.cs)
app.MapControllers();

// Log out (POST only). The login, register and change-password pages are Razor components.
app.MapAccountEndpoints();

app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

app.Run();
