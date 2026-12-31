using CyberHeist.Infrastructure.Identity;

namespace CyberHeist.Api.Services;

public interface IJwtTokenService
{
    (string Token, DateTime ExpiresAtUtc) GenerateToken(ApplicationUser user, IReadOnlyList<string> roles);
}
