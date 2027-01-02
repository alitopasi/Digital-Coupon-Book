using System.Security.Claims;
using System.Text;
using CouponBook.Data.Entities;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace CouponBook.Business.Auth;

public record AccessToken(
    string Value,
    int ExpiresInSeconds);

public interface ITokenService
{
    AccessToken CreateAccessToken(
        User user,
        bool isProvider);

    AccessToken CreateAdminAccessToken(
        Admin admin);
}

public class TokenService : ITokenService
{
    private readonly JwtOptions _o;

    private readonly JsonWebTokenHandler _h = new();

    public TokenService(IOptions<JwtOptions> options)
    {
        _o = options.Value;
    }

    // ==========================================
    // Customer and Provider JWT
    // ==========================================

    public AccessToken CreateAccessToken(
        User user,
        bool isProvider)
    {
        var claims = new List<Claim>
        {
            new("sub", user.Id.ToString()),

            new("jti", Guid.NewGuid().ToString()),

            new("account_type", "User")
        };

        if (user.IsCustomer)
        {
            claims.Add(new Claim(
                "role",
                "Customer"));
        }

        if (isProvider)
        {
            claims.Add(new Claim(
                "role",
                "Provider"));
        }

        return GenerateToken(claims);
    }

    // ==========================================
    // Admin JWT
    // ==========================================

    public AccessToken CreateAdminAccessToken(
        Admin admin)
    {
        if (!admin.IsActive ||
            !AdminActivation.IsComplete(admin))
        {
            throw new InvalidOperationException(
                "Admin account is not active or activated.");
        }

        var claims = new List<Claim>
        {
            new("sub", $"admin:{admin.Id}"),

            new("jti", Guid.NewGuid().ToString()),

            new("account_type", "Admin"),

            new("admin_id", admin.Id.ToString()),

            new("session_version", admin.SessionVersion.ToString()),

            new("role", "Admin")
        };

        return GenerateToken(claims);
    }

    // ==========================================
    // Generate JWT
    // ==========================================

    private AccessToken GenerateToken(
        List<Claim> claims)
    {
        var lifetime = TimeSpan.FromMinutes(
            _o.AccessTokenMinutes);

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _o.Issuer,

            Audience = _o.Audience,

            Subject = new ClaimsIdentity(claims),

            Expires = DateTime.UtcNow.Add(lifetime),

            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(_o.SigningKey)),

                SecurityAlgorithms.HmacSha256)
        };

        var token = _h.CreateToken(descriptor);

        return new AccessToken(
            token,
            (int)lifetime.TotalSeconds);
    }
}