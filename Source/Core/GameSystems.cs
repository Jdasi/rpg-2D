using RPG.Dialogue;
using RPG.FX;
using RPG.FX.Cinematics;
using RPG.Party;
using RPG.UI.Menus;
using System.Diagnostics.CodeAnalysis;

namespace RPG.Core;

internal static class GameSystems
{
    [NotNull] public static PartyManager? PartyManager = null;
    [NotNull] public static PauseMenu? PauseMenu = null;
    [NotNull] public static CinematicManager? CinematicManager = null;
    [NotNull] public static HitStop? HitStop = null;
    [NotNull] public static DialogueRunner? DialogueRunner = null;
    [NotNull] public static ParallaxManager? ParallaxManager = null;

    public static void Cleanup()
    {
        PauseMenu.Cleanup();
        CinematicManager.Cleanup();
        DialogueRunner.Cleanup();
        ParallaxManager.Cleanup();

        PartyManager = null;
        PauseMenu = null;
        CinematicManager = null;
        HitStop = null;
        DialogueRunner = null;
        ParallaxManager = null;
    }
}
