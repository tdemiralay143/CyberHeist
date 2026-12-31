using System.ComponentModel.DataAnnotations;
using CyberHeist.Application.DTOs.Engine;

namespace CyberHeist.Application.DTOs.Saves;

public sealed record SaveGameRequestDto(
    [property: Required(ErrorMessage = "Kayıt slot adı zorunludur.")]
    [property: StringLength(60, MinimumLength = 1, ErrorMessage = "Kayıt slot adı 1 ile 60 karakter arasında olmalıdır.")]
    string SlotName,
    [property: Required(ErrorMessage = "Oyun durumu zorunludur.")]
    GameStateSnapshotDto Snapshot);
