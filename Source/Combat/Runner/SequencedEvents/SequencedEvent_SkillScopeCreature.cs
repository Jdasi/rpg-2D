using RPG.Animation;
using RPG.Cameras;
using RPG.Combat.Participants;
using RPG.Core.Components;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;

namespace RPG.Combat.Runner.SequencedEvents;

internal class SequencedEvent_SkillScopeCreature : SequencedEvent_Skill
{
    [NotNull] public CombatParticipant? Target { get; init; } = null;

    protected override void HandleStart()
    {
        User.Battler.SetFacing(User.CalculateFacing(Target));

        if (Skill.Range > 1)
        {
            Vector2 center = (User.Transform.Translation2D + Target.Transform.Translation2D) / 2;
            GameCamera.SetTrackingTarget(center);
        }
    }

    protected override void HandleSkillAnimationEventFired(SpriteAnimatorComponent sender, AnimationIds animationId, AnimationEventConfig config)
    {
        switch (config.EventId)
        {
            case AnimationEventIds.Target:
            {
                if (Skill.TargetEffectAnimation != null)
                {
                    CreateEffect(Skill.TargetEffectAnimation, Target, 1);
                }
            } break;
        }
    }

    protected override void HandleHit()
    {
        ResolveTarget(Target);
    }
}
