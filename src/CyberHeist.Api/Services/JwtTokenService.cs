using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using CyberHeist.Infrastructure.Identity;
using Microsoft.IdentityModel.Tokens;

namespace CyberHeist.Api.Services;

public sealed class JwtTokenService : IJwtTokenService
{
    private const int MinKeyLength = 32;
    private const int DefaultExpireMinutes = 120;

    private readonly IConfiguration _configuration;

    public JwtTokenService(IConfiguration configuration)
    {
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
    }

    public (string Token, DateTime ExpiresAtUtc) GenerateToken(
        ApplicationUser user,
        IReadOnlyList<string> roles)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(roles);

        string? key = _configuration["Jwt:Key"];
        if (string.IsNullOrWhiteSpace(key) || key.Length < MinKeyLength)
        {
            throw new InvalidOperationException(
                "JWT imza anahtarı ('Jwt:Key') yapılandırılmamış veya en az 32 karakter uzunluğunda değil.");
        }

        string issuer = _configuration["Jwt:Issuer"] ?? "CyberHeist.Api";
        string audience = _configuration["Jwt:Audience"] ?? "CyberHeist.Client";
        int expireMinutes = int.TryParse(_configuration["Jwt:ExpireMinutes"], out int parsed) && parsed > 0
            ? parsed
            : DefaultExpireMinutes;

        var expiresAtUtc = DateTime.UtcNow.AddMinutes(expireMinutes);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id),
            new(JwtRegisteredClaimNames.Sub, user.Id),
            new(ClaimTypes.Email, user.Email ?? string.Empty),
            new(JwtRegisteredClaimNames.Email, user.Email ?? string.Empty),
            new(ClaimTypes.Name, user.UserName ?? user.Email ?? string.Empty),
            new("DisplayName", string.IsNullOrWhiteSpace(user.DisplayName) ? (user.UserName ?? "Hacker") : user.DisplayName),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        foreach (string role in roles)
        {
            if (!string.IsNullOrWhiteSpace(role))
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            }
        }

        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));
        var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);

        var tokenDescriptor = new JwtSecurityToken(
            issuer: issuer,
            audience: audience,
            claims: claims,
            expires: expiresAtUtc,
            signingCredentials: credentials);

        string token = new JwtSecurityTokenHandler().WriteToken(tokenDescriptor);
        return (token, expiresAtUtc);
    }
}
