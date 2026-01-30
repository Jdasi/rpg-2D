using Aleya;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;

namespace RPG.Core;

internal enum LogChannel
{
    Helpers,
    Game,
    FSM,
    AssetManager,
    Assets,
    UICamera,
    GameCamera,
    AudioClipManager,
    PartyManager,
    NavGrid,
    CombatRunner,
    CombatParticipant,
    CombatSequenceBuilder,
    CombatConditionManager,
    CombatUI,
    ActionFrame,
    PartyFrame,
    UnitFrame,
    SkillConfig,
    SkillFactory,
    SkillManager,
    SkillEffects,
    TextPopupManager,
    SpriteAnimatorComponent,
    AnimatedSprite,
    UIManager,
    UILayer,
    UILayerHandle,
    GridHighlighter,
    GridTargetingHelper,
    AIRunner,
    DialogueRunner,
    Scenario,
    JobRunner,
    LoadScreen,
    CinematicManager,
    Coroutines,
}

internal static class Log
{
    [Conditional("DEBUG")]
    public static void Line(LogChannel channel, string line)
    {
        Aleya.Console.Log(channel.ToString(), line);
    }

    [Conditional("DEBUG")]
    public static void Assert([DoesNotReturnIf(false)] bool condition, LogChannel channel, string line)
    {
        AleyaDebug.Assert(condition, $"[{channel}] {line}");
    }
}
