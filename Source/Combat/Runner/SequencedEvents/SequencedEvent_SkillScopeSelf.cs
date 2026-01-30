using RPG.Combat.UI;
using RPG.Core;

namespace RPG.Combat.Runner.SequencedEvents;

internal class SequencedEvent_SkillScopeSelf : SequencedEvent_Skill
{
    public GridTargetingResult? TargetingResult { get; init; }

    protected override void HandleHit()
    {
        if (Skill.CanTargetSelf)
        {
            ResolveTarget(User);
        }

        if (TargetingResult == null)
        {
            return;
        }

        var targets = TargetingResult.FindTargets(Directions.All, Runner, User, Skill);

        if (targets == null)
        {
            return;
        }

        foreach (var target in targets)
        {
            ResolveTarget(target, TargetingResult.Options[0].Coords);
        }
    }
}
