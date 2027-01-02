using System.Security.Claims;
using System.Security.Cryptography;
using CyberHeist.Api.Services;
using CyberHeist.Application.DTOs.Auth;
using CyberHeist.Domain.Constants;
using CyberHeist.Infrastructure.Identity;
using CyberHeist.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CyberHeist.Api.Controllers;

[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public sealed class AuthController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IConfiguration _configuration;
    private readonly CyberHeistDbContext _dbContext;
    private readonly ILogger<AuthController> _logger;

    public AuthController(
        UserManager<ApplicationUser> userManager,
        IJwtTokenService jwtTokenService,
        IConfiguration configuration,
        CyberHeistDbContext dbContext,
        ILogger<AuthController> logger)
    {
        _userManager = userManager ?? throw new ArgumentNullException(nameof(userManager));
        _jwtTokenService = jwtTokenService ?? throw new ArgumentNullException(nameof(jwtTokenService));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    [HttpPost("register")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AuthResponseDto>> Register([FromBody] RegisterRequestDto request)
    {
        string normalizedEmail = request.Email.Trim();
        var existingUser = await _userManager.FindByEmailAsync(normalizedEmail);
        if (existingUser is not null)
        {
            return Conflict(new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "E-posta Kayıtlı",
                Detail = "Bu e-posta adresi ile kayıtlı bir hesap zaten mevcut."
            });
        }

        var user = new ApplicationUser
        {
            UserName = normalizedEmail,
            Email = normalizedEmail,
            DisplayName = request.DisplayName.Trim(),
            CreatedAtUtc = DateTime.UtcNow
        };

        var createResult = await _userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            string errors = string.Join(" ", createResult.Errors.Select(e => e.Description));
            return BadRequest(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Kayıt Başarısız",
                Detail = errors
            });
        }

        var roleResult = await _userManager.AddToRoleAsync(user, AppRoles.User);
        if (!roleResult.Succeeded)
        {
            _logger.LogError(
                "Yeni kullanıcıya varsayılan rol atanamadı; kullanıcı kaydı geri alınıyor. UserId: {UserId}",
                user.Id);
            await _userManager.DeleteAsync(user);

            return Problem(
                statusCode: StatusCodes.Status500InternalServerError,
                title: "Rol Atama Hatası",
                detail: "Kullanıcı hesabı oluşturulurken rol ataması yapılamadı. Lütfen tekrar deneyin.");
        }

        var roles = (await _userManager.GetRolesAsync(user)).ToList();
        var (token, expiresAtUtc) = _jwtTokenService.GenerateToken(user, roles);

        var response = new AuthResponseDto(
            token,
            expiresAtUtc,
            user.Id,
            user.Email ?? string.Empty,
            user.DisplayName,
            roles);

        return CreatedAtAction(nameof(Me), response);
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponseDto>> Login([FromBody] LoginRequestDto request)
    {
        string normalizedEmail = request.Email.Trim();
        var user = await _userManager.FindByEmailAsync(normalizedEmail);
        if (user is null)
        {
            return Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Kimlik Doğrulama Hatası",
                Detail = "E-posta adresi veya parola hatalı."
            });
        }

        if (await _userManager.IsLockedOutAsync(user))
        {
            return Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Hesap Kilitli",
                Detail = "Çok fazla başarısız giriş denemesi nedeniyle hesap geçici olarak kilitlendi."
            });
        }

        bool isPasswordValid = await _userManager.CheckPasswordAsync(user, request.Password);
        if (!isPasswordValid)
        {
            await _userManager.AccessFailedAsync(user);
            return Unauthorized(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Kimlik Doğrulama Hatası",
                Detail = "E-posta adresi veya parola hatalı."
            });
        }

        await _userManager.ResetAccessFailedCountAsync(user);

        var roles = (await _userManager.GetRolesAsync(user)).ToList();
        var (token, expiresAtUtc) = _jwtTokenService.GenerateToken(user, roles);

        return Ok(new AuthResponseDto(
            token,
            expiresAtUtc,
            user.Id,
            user.Email ?? string.Empty,
            user.DisplayName,
            roles));
    }

    [HttpPost("guest-login")]
    [AllowAnonymous]
    [ProducesResponseType(typeof(AuthResponseDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<AuthResponseDto>> GuestLogin()
    {
        string demoEmail = (_configuration["Seed:UserEmail"] ?? "hacker@cyberheist.local").Trim();
        var user = await _userManager.FindByEmailAsync(demoEmail);

        if (user is null)
        {
            user = new ApplicationUser
            {
                UserName = demoEmail,
                Email = demoEmail,
                EmailConfirmed = true,
                DisplayName = "Misafir Hacker",
                CreatedAtUtc = DateTime.UtcNow
            };

            string randomSecret = Convert.ToBase64String(RandomNumberGenerator.GetBytes(24)) + "aA1!";
            var createResult = await _userManager.CreateAsync(user, randomSecret);
            if (!createResult.Succeeded)
            {
                string errors = string.Join(" ", createResult.Errors.Select(e => e.Description));
                _logger.LogError("Misafir hesabı otomatik oluşturulamadı: {Errors}", errors);
                return Problem(
                    statusCode: StatusCodes.Status500InternalServerError,
                    title: "Misafir Girişi Hatası",
                    detail: "Misafir hesabı başlatılamadı. Lütfen tekrar deneyin.");
            }

            await _userManager.AddToRoleAsync(user, AppRoles.User);
        }

        var roles = (await _userManager.GetRolesAsync(user)).ToList();
        if (roles.Contains(AppRoles.Admin, StringComparer.OrdinalIgnoreCase))
        {
            return Forbid();
        }

        if (roles.Count == 0)
        {
            await _userManager.AddToRoleAsync(user, AppRoles.User);
            roles.Add(AppRoles.User);
        }

        // Her yeni misafir oturumu temiz (Bölüm 1, sıfır skor/kayıt) başlar
        await PurgeGuestDataAsync(user.Id, HttpContext.RequestAborted);

        var (token, expiresAtUtc) = _jwtTokenService.GenerateToken(user, roles);
        return Ok(new AuthResponseDto(
            token,
            expiresAtUtc,
            user.Id,
            user.Email ?? string.Empty,
            user.DisplayName,
            roles));
    }

    [HttpPost("guest-reset")]
    [Authorize]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ResetGuestSession(CancellationToken cancellationToken)
    {
        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        string? email = User.FindFirstValue(ClaimTypes.Email);
        string demoEmail = (_configuration["Seed:UserEmail"] ?? "hacker@cyberheist.local").Trim();

        if (string.IsNullOrWhiteSpace(userId)
            || string.IsNullOrWhiteSpace(email)
            || !string.Equals(email.Trim(), demoEmail, StringComparison.OrdinalIgnoreCase)
            || User.IsInRole(AppRoles.Admin))
        {
            return NoContent();
        }

        await PurgeGuestDataAsync(userId, cancellationToken);
        return NoContent();
    }

    private async Task PurgeGuestDataAsync(string userId, CancellationToken cancellationToken)
    {
        await _dbContext.GameScores
            .IgnoreQueryFilters()
            .Where(s => s.UserId == userId)
            .ExecuteDeleteAsync(cancellationToken);

        await _dbContext.GameSaves
            .IgnoreQueryFilters()
            .Where(s => s.UserId == userId)
            .ExecuteDeleteAsync(cancellationToken);

        await _dbContext.HeatmapEntries
            .IgnoreQueryFilters()
            .Where(h => h.UserId == userId)
            .ExecuteDeleteAsync(cancellationToken);
    }

    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(UserProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserProfileDto>> Me()
    {
        string? userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
        {
            return Unauthorized();
        }

        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return NotFound();
        }

        var roles = (await _userManager.GetRolesAsync(user)).ToList();

        return Ok(new UserProfileDto(
            user.Id,
            user.Email ?? string.Empty,
            user.DisplayName,
            roles,
            user.CreatedAtUtc));
    }
}
