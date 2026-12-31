using System.ComponentModel.DataAnnotations;

namespace CyberHeist.Application.DTOs.Auth;

public sealed class RegisterRequestDto
{
    [Required(ErrorMessage = "Görünen ad zorunludur.")]
    [StringLength(64, MinimumLength = 2, ErrorMessage = "Görünen ad 2 ile 64 karakter arasında olmalıdır.")]
    public string DisplayName { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta adresi zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [StringLength(128, ErrorMessage = "E-posta adresi en fazla 128 karakter olabilir.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Parola zorunludur.")]
    [StringLength(100, MinimumLength = 6, ErrorMessage = "Parola en az 6, en fazla 100 karakter olmalıdır.")]
    public string Password { get; set; } = string.Empty;
}
