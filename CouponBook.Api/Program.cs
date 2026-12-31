using CouponBook.Business.Auth;
using CouponBook.Business.Catalog;
using CouponBook.Business.Dashboard;
using CouponBook.Business.Redemptions;
using CouponBook.Business.Reports;
using CouponBook.Business.Sales;
using CouponBook.Data;
using CouponBook.Data.Entities;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using CouponBook.Api.Seeders;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter())); 
builder.Services.AddOpenApi();

// قاعدة البيانات
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IQrTokenService, QrTokenService>();
builder.Services.AddScoped<IRedemptionService, RedemptionService>();

builder.Services.AddScoped<IReportsService, ReportsService>();

builder.Services.AddScoped<IProviderDashboardService, ProviderDashboardService>();
builder.Services.AddScoped<IAdminDashboardService, AdminDashboardService>();

builder.Services.AddScoped<IQrTokenService, QrTokenService>();

// Identity is used as the user store; customer login is mobile + WhatsApp OTP.
builder.Services.AddIdentityCore<User>(options =>
    {
        options.User.RequireUniqueEmail = false;
        options.Password.RequiredLength = 8;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
    }).AddEntityFrameworkStores<AppDbContext>()
      .AddDefaultTokenProviders();

// إعدادات JWT
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection("Jwt"));
var jwt = builder.Configuration.GetSection("Jwt").Get<JwtOptions>()
    ?? throw new InvalidOperationException("Missing Jwt configuration.");
if (string.IsNullOrWhiteSpace(jwt.SigningKey) || jwt.SigningKey.Length < 32)
    throw new InvalidOperationException("Jwt:SigningKey must be set (at least 32 characters). Use user-secrets.");
// إعدادات الدفع
builder.Services.Configure<PaymentOptions>(builder.Configuration.GetSection("Payment"));
var paymentOptions = builder.Configuration.GetSection("Payment").Get<PaymentOptions>();
if (paymentOptions is null || paymentOptions.WebhookSecret.Length < 32)
    throw new InvalidOperationException("Payment:WebhookSecret must be set (at least 32 characters). Use user-secrets.");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = "sub",
            RoleClaimType = "role"
        };
    });
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("ActiveAdmin", policy =>
    {
        policy.RequireAuthenticatedUser();

        policy.RequireRole("Admin");

        policy.RequireClaim("account_type", "Admin");

        policy.RequireAssertion(async context =>
        {
            if (context.Resource is not HttpContext httpContext)
                return false;

            var adminIdClaim = context.User
                .FindFirst("admin_id")?.Value;

            if (!int.TryParse(adminIdClaim, out var adminId)
                || adminId <= 0)
            {
                return false;
            }

            var subject = context.User
                .FindFirst("sub")?.Value;

            if (subject != $"admin:{adminId}")
                return false;

            var db = httpContext.RequestServices
                .GetRequiredService<AppDbContext>();

            return await db.Admins
                .AsNoTracking()
                .AnyAsync(
                    admin =>
                        admin.Id == adminId &&
                        admin.IsActive &&
                        admin.IsActivated,
                    httpContext.RequestAborted);
        });
    });
});

// تحديد المعدل: 10 طلبات بالدقيقة لكل عنوان IP على التسجيل والدخول
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1)
            }));
});

// خدمات الطبقة Business
builder.Services.AddSingleton<ITokenService, TokenService>();
builder.Services.AddScoped<IAccountService, AccountService>();
builder.Services.AddScoped<ICatalogService, CatalogService>();
builder.Services.AddSingleton<MockPaymentProvider>();
builder.Services.AddSingleton<IPaymentProvider>(sp => sp.GetRequiredService<MockPaymentProvider>());
builder.Services.AddScoped<IPurchaseService, PurchaseService>();
builder.Services.AddScoped<IRedemptionService, RedemptionService>();
builder.Services.AddScoped<IWhatsAppSender, WhatsAppSender>();

var app = builder.Build();

await AdminSeeder.SeedAsync(
    app.Services,
    app.Configuration);

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
}

app.UseHttpsRedirection();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapGet("/api/health", () => Results.Ok(new { status = "ok" }));


app.Run();
public partial class Program { }