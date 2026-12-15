using UnityEngine;

/// <summary>
/// Holds persistent cross-scene match selections and scene constants.
/// </summary>
public static class GameSessionData
{
    public enum FighterChoice { GojoSatoru, RyomenSukuna }

    public const string SceneMainMenu = "MainMenu";
    public const string SceneCharacterSelect = "CharacterSelect";
    public const string SceneBattleArena = "BattleArena";

    public static FighterChoice SelectedCharacter { get; set; } = FighterChoice.GojoSatoru;
    public static int RoundsToWin { get; set; } = 2; // Best of 3

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetDefaults()
    {
        SelectedCharacter = FighterChoice.GojoSatoru;
        RoundsToWin = 2;
    }
}
