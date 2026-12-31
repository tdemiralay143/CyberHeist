using CyberHeist.Domain.Enums;

namespace CyberHeist.Web.Helpers;

public static class GameDisplayHelper
{
    public static string TranslateMode(GameMode mode) => mode switch
    {
        GameMode.SinglePlayer => "Tek Kişilik",
        GameMode.LocalTwoPlayer => "2 Kişilik Lokal",
        GameMode.VsAi => "Bilgisayara Karşı",
        GameMode.LocalAsymmetric => "2 Kişilik Asimetrik",
        _ => mode.ToString()
    };

    public static string TranslateDifficulty(DifficultyLevel level) => level switch
    {
        DifficultyLevel.Easy => "Kolay",
        DifficultyLevel.Medium => "Orta",
        DifficultyLevel.Hard => "Zor",
        _ => level.ToString()
    };
}
