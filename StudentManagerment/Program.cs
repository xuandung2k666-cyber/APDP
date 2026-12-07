using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using StudentManagerment.Data;
using StudentManagerment.Models;
using StudentManagerment.Repositories;
using StudentManagerment.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
var dataDirectory = builder.Configuration["Data:Directory"];
if (string.IsNullOrWhiteSpace(dataDirectory))
{
    dataDirectory = "App_Data";
}

var resolvedDataDirectory = Path.IsPathRooted(dataDirectory)
    ? dataDirectory
    : Path.Combine(builder.Environment.ContentRootPath, dataDirectory);
builder.Services.AddSingleton(new CsvSchoolData(resolvedDataDirectory));

var signingKey = builder.Configuration["Jwt:SigningKey"];
if (string.IsNullOrWhiteSpace(signingKey) || Encoding.UTF8.GetByteCount(signingKey) < 32)
{
    throw new InvalidOperationException("Set Jwt:SigningKey to a secret of at least 32 UTF-8 bytes using user-secrets or environment variables.");
}

var issuer = builder.Configuration["Jwt:Issuer"] ?? "StudentManagerment";
var audience = builder.Configuration["Jwt:Audience"] ?? "StudentManagerment.Client";
var jwtOptions = new JwtTokenOptions(signingKey, issuer, audience, 60);
var signingKeyBytes = Encoding.UTF8.GetBytes(signingKey);

builder.Services
    .AddAuthentication(options =>
    {
        options.DefaultAuthenticateScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        options.DefaultChallengeScheme = CookieAuthenticationDefaults.AuthenticationScheme;
        options.DefaultSignInScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    })
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
        options.SlidingExpiration = true;
    })
    .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtOptions.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(signingKeyBytes),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = ClaimTypes.Name,
            RoleClaimType = ClaimTypes.Role
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder(CookieAuthenticationDefaults.AuthenticationScheme)
        .RequireAuthenticatedUser()
        .Build();
});
builder.Services.AddSingleton(jwtOptions);
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<IJwtTokenService, JwtTokenService>();

builder.Services.AddScoped<IStudentRepository, StudentRepository>();
builder.Services.AddScoped<ICourseRepository, CourseRepository>();
builder.Services.AddScoped<IInstructorRepository, InstructorRepository>();
builder.Services.AddScoped<IUserRepository, UserRepository>();

builder.Services.AddScoped<IStudentService, StudentService>();
builder.Services.AddScoped<ICourseService, CourseService>();
builder.Services.AddScoped<IInstructorService, InstructorService>();
builder.Services.AddScoped<IAccountService, AccountService>();

var app = builder.Build();

var adminEmail = app.Configuration["AdminSeed:Email"];
var adminPassword = app.Configuration["AdminSeed:Password"];
if (app.Environment.IsDevelopment())
{
    adminEmail ??= "admin@gmail.com";
    adminPassword ??= "123456";
}

if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
{
    throw new InvalidOperationException("Configure AdminSeed:Email and AdminSeed:Password for the initial administrator.");
}

if (!app.Environment.IsDevelopment() && adminPassword.Length < 8)
{
    throw new InvalidOperationException("AdminSeed:Password must contain at least 8 characters outside Development.");
}

using (var scope = app.Services.CreateScope())
{
    var accounts = scope.ServiceProvider.GetRequiredService<IAccountService>();
    accounts.EnsureBootstrapAdmin(
        adminEmail,
        adminPassword,
        app.Configuration["AdminSeed:DisplayName"] ?? "System Administrator");
    accounts.EnsureAllLecturerProfiles();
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
app.MapStaticAssets().AllowAnonymous();
app.MapControllers();
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

public partial class Program;
