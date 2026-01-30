using Aleya.Scene;
using Aleya.Scene.Components;

namespace RPG.Core;

internal static class ZOrdering
{
    // Mask: Game
    public const int GAME_PARALLAX_FAR          = -10000;
    public const int GAME_MAP_BASE              = -1000;
    public const int GAME_MAP_SYSTEM            = 1;
    public const int GAME_BATTLER_BASE          = 500;
    public const int GAME_BATTLER_BASE_ALIVE    = 10000;
    public const int GAME_ENVIRONMENT           = 20000;
    public const int GAME_PARALLAX_NEAR         = 30000;
    public const int GAME_FOCUS_FADE            = 40000;
    public const int GAME_BATTLER_HEALTH        = 50000;
    public const int GAME_TEXT_POPUP            = 60000;
    public const int GAME_DIALOGUE              = 70000;
    public const int GAME_CINEMATIC_BARS        = 80000;

    // Mask: UI
    public const int UI_BASE                    = 100000;
    public const int UI_BASE_CUSTOM             = 110000;
    public const int UI_TOOLTIP                 = 200000;
    public const int UI_LOADING_SCREEN          = 300000;

    public static int Calculate(float worldY, int offset = 0)
    {
        return (int)(-worldY * 0.5f) + offset;
    }

    public static int Calculate(SceneNode node, int offset = 0)
    {
        return Calculate(node.WorldTransform.Translation.Y, offset);
    }

    public static int Calculate(Component component, int offset = 0)
    {
        return Calculate(component.WorldTransform?.Translation.Y ?? 0, offset);
    }
}
