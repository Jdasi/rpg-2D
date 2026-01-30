using RPG.Combat.UI;
using RPG.Core;
using System.Diagnostics.CodeAnalysis;

namespace RPG.Combat.Runner.SequencedEvents;

internal class SequencedEvent_SkillScopeArea : SequencedEvent_Skill
{
    [NotNull] public GridTargetingResult? TargetingResult { get; init; } = null;

    protected override void HandleStart()
    {
        Log.Assert(TargetingResult.Options.Count == 1, LogChannel.CombatRunner, $"[{GetType().Name}] OnStart - invalid options");
        User.Battler.SetFacing(TargetingResult.Direction);
    }

    protected override void HandleHit()
    {
        var targets = TargetingResult.FindTargets(Directions.All, Runner, User, Skill);

        if (targets == null)
        {
            return;
        }

        var coords = TargetingResult.FindCoords(Directions.All);

        foreach (var target in targets)
        {
            ResolveTarget(target, coords);
        }
    }
}
