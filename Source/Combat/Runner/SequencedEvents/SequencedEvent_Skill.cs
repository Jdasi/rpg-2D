using Aleya.Math;
using RPG.Animation;
using RPG.Combat.Participants;
using RPG.Core;
using RPG.Core.Components;
using RPG.Core.Nodes;
using RPG.Skills;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;

namespace RPG.Combat.Runner.SequencedEvents;

internal abstract class SequencedEvent_Skill : SequencedEvent
{
    [NotNull] public CombatParticipant? User { get; init; } = null;
    [NotNull] public SkillConfig? Skill { get; init; } = null;
    public bool Boosted { get; init; }

    private readonly List<AnimatedSprite> _effectAnimations = [];

    private bool _doneHit;

    protected sealed override void OnStart()
    {
        User.Battler.Animator.AnimationEventFired += OnAnimationEventFired;

        CreateEffect(Skill.UserEffectAnimation, User, -1);
        HandleStart();

        User.Battler.PlayTempAnimation(Skill.UserAnimationId);
    }

    protected sealed override void OnUpdate()
    {
        if (_effectAnimations.Count > 0)
        {
            for (int i = _effectAnimations.Count - 1; i >= 0; --i)
            {
                var anim = _effectAnimations[i];
                anim.Update();

                if (anim.IsRunning)
                {
                    continue;
                }

                anim.DetachFromParent();
                _effectAnimations.RemoveAt(i);
            }

            if (_effectAnimations.Count > 0)
            {
                return;
            }
        }

        if (!Runner.AreAllParticipantsSettled())
        {
            return;
        }

        if (!_doneHit)
        {
            Log.Line(LogChannel.CombatRunner, $"[{GetType().Name}] OnUpdate - no Hit event, using fallback");
            DoHit();

            return;
        }

        Finish();
    }

    protected sealed override void OnFinish(bool terminating)
    {
        User.Battler.Animator.AnimationEventFired -= OnAnimationEventFired;

        if (_effectAnimations != null)
        {
            for (int i = 0; i < _effectAnimations.Count; ++i)
            {
                _effectAnimations[i].DetachFromParent();
            }
        }

        User.HandleSkillPerformed(Skill, Boosted);
    }

    protected virtual void HandleStart() { }
    protected virtual void HandleSkillAnimationEventFired(SpriteAnimatorComponent sender, AnimationIds animationId, AnimationEventConfig config) { }
    protected virtual void HandleHit() { }

    protected void CreateEffect(EffectAnimationConfig? animation, Vector2 position, int zOrder, bool startEnabled = true)
    {
        if (animation == null)
        {
            return;
        }

        _effectAnimations.Add(AnimatedSprite.Instantiate(new AnimatedSpriteSettings
        {
            Animation = animation,
            Position = position,
            ZOrder = zOrder,
            StartEnabled = startEnabled,
            StartFlipped = User.Battler.Facing is Directions.Right or Directions.Left,
            EventFiredHandler = OnAnimationEventFired,
        }));
    }

    protected void CreateEffect(EffectAnimationConfig? config, CombatParticipant target, int zOrderOffset, bool startEnabled = true)
    {
        CreateEffect(config, target.Battler.Sprite.WorldTransform!.Translation2D, target.Battler.Sprite.ZOrder + zOrderOffset, startEnabled);
    }

    protected void ResolveTarget(CombatParticipant target, IEnumerable<Vector2i>? customArea = null)
    {
        var result = SkillEffects.Resolve(Skill, User, target, customArea ?? target.Area, Runner, Grid, Boosted);
        target.React(result);

        if (Skill.LifeEffectId is LifeEffectIds.Damage)
        {
            float hitStop = result.WasCrit ? 0.12f : 0.08f;

            if (Boosted)
            {
                hitStop *= 1.5f;
            }

            GameSystems.HitStop.Trigger(hitStop);
        }
    }

    private void OnAnimationEventFired(SpriteAnimatorComponent sender, AnimationIds animationId, AnimationEventConfig config)
    {
        switch (config.EventId)
        {
            case AnimationEventIds.Hit:
            {
                DoHit();
            } break;
        }

        HandleSkillAnimationEventFired(sender, animationId, config);
    }

    private void DoHit()
    {
        HandleHit();
        _doneHit = true;
    }
}
