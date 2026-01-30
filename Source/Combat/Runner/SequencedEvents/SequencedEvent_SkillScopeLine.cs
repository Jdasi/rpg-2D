using RPG.Combat.UI;
using RPG.Core;
using RPG.Skills;
using System.Diagnostics.CodeAnalysis;

namespace RPG.Combat.Runner.SequencedEvents;

internal class SequencedEvent_SkillScopeLine : SequencedEvent_Skill
{
    [NotNull] public GridTargetingResult? TargetingResult { get; init; } = null;

    protected override void HandleStart()
    {
        User.Battler.SetFacing(TargetingResult.Direction);
    }

    protected override void HandleHit()
    {
        if (Skill.CanTargetSelf)
        {
            ResolveTarget(User);
        }

        Directions directions = TargetingResult.Direction;

        if (Skill.Scope is SkillScopes.FrontBack)
        {
            directions |= TargetingResult.Direction.Opposite();
        }

        var targets = TargetingResult.FindTargets(directions, Runner, User, Skill);

        if (targets == null)
        {
            return;
        }

        var coords = TargetingResult.FindCoords(directions);

        foreach (var target in targets)
        {
            ResolveTarget(target, coords);
        }
    }
}
