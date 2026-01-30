using RPG.Cameras;
using RPG.Combat.Participants;
using RPG.Combat.UI;
using RPG.Core;
using RPG.Skills;
using System.Diagnostics.CodeAnalysis;

namespace RPG.Combat.Runner.SequencedEvents
{
    internal class SequencedEvent_FocusFadeIn : SequencedEvent
    {
        [NotNull] public CombatParticipant? User { get; init; } = null;
        [NotNull] public SkillConfig? Skill { get; init; } = null;
        [NotNull] public Area? Area { get; init; } = null;
        [NotNull] public GridTargetingResult? TargetingResult { get; init; } = null;

        private const float EXTRA_DELAY_DURATION = 0.15f;

        private float _finishTime;

        protected override void OnStart()
        {
            User.SetFocused(true);

            if (TargetingResult != null)
            {
                User.Battler.SetFacing(TargetingResult.Direction);
            }
            else if (Area != null)
            {
                User.Battler.SetFacing(User.Area.CalculateFacing(Area.Value));
            }

            if (Area != null
                && Runner.TryGetAliveParticipant(Area.Value, out var otherParticipant))
            {
                otherParticipant.SetFocused(true);
            }

            if (TargetingResult != null)
            {
                var targets = TargetingResult.FindTargets(TargetingResult.Direction, Runner, User, Skill);
                FocusValidTargets(targets);

                if (Skill.Scope is SkillScopes.FrontBack)
                {
                    targets = TargetingResult.FindTargets(TargetingResult.Direction.Opposite(), Runner, User, Skill);
                    FocusValidTargets(targets);
                }
            }

            GameCamera.FocusFadeIn();

            return;

            void FocusValidTargets(CombatParticipant[]? targets)
            {
                if (targets == null)
                {
                    return;
                }

                foreach (var target in targets)
                {
                    if (Runner.IsTargetValidForSkill(User, target, Skill))
                    {
                        target.SetFocused(true);
                    }
                }
            }
        }

        protected override void OnUpdate()
        {
            if (!GameCamera.IsFocusFadedIn())
            {
                return;
            }

            if (_finishTime == 0)
            {
                _finishTime = Time.ScaledPlayTime + EXTRA_DELAY_DURATION;
            }
            else if (Time.ScaledPlayTime >= _finishTime)
            {
                Finish();
            }
        }
    }
}
