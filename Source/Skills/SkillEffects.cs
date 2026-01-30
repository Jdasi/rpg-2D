using Aleya.Math;
using RPG.Characters;
using RPG.Combat;
using RPG.Combat.AI;
using RPG.Combat.Participants;
using RPG.Combat.Runner;
using RPG.Core;

namespace RPG.Skills;

internal static class SkillEffects
{
    public static SkillEffectResult Resolve(this SkillConfig skill, CombatParticipant user, CombatParticipant target,
        IEnumerable<Vector2i> affectedCoords, CombatRunner runner, NavGrid grid, bool boosted)
    {
        int value = 0;
        Directions slideDirection = default;
        Area slideArea = default;

        int prevHealth = target.Character.Stats.Health;
        bool wasDodged = !boosted && DetermineDodge(out slideDirection, out slideArea);
        bool wasBlocked = false;
        bool wasCrit = false;

        if (!wasDodged)
        {
            target.ConditionManager.Remove(skill.RemoveConditionInfo);

            wasBlocked = DetermineBlock();
            wasCrit = skill.CanCrit && Rand.RollUnder(user.Character.Stats.CritChance);
            DeterminePush(out slideDirection, out slideArea);

            if (skill.LifeEffectId is not LifeEffectIds.Invalid)
            {
                value = CalculateValue(ref wasBlocked);

                if (boosted)
                {
                    value = (int)(value * 1.5f);
                }

                if (skill.LifeEffectId is LifeEffectIds.Damage)
                {
                    target.Character.Stats.Damage(value);
                }
                else
                {
                    target.Character.Stats.Heal(value);
                }
            }

            target.ConditionManager.Apply(skill.ApplyConditionInfo);
            target.AdjustAP(skill.TargetRegen.AP);
            target.AdjustTP(skill.TargetRegen.TP);
            target.AdjustMovement(skill.TargetRegen.Movement);
        }

        return new SkillEffectResult
        {
            LifeEffectId = skill.LifeEffectId,
            Value = value,
            PrevHealth = prevHealth,
            NewHealth = target.Character.Stats.Health,
            WasCrit = wasCrit,
            WasDodged = wasDodged,
            WasBlocked = wasBlocked,
            SourceDirection = user.Battler.Facing,
            SlideDirection = slideDirection,
            SlideArea = slideArea,
        };

        bool DetermineDodge(out Directions dodgeDirection, out Area dodgeArea)
        {
            dodgeDirection = Directions.None;
            dodgeArea = default;

            if (!skill.IsDodgeable)
            {
                return false;
            }

            if (!Rand.RollUnder(target.Character.Stats.DodgeChance))
            {
                return false;
            }

            runner.RefreshAreasBlocked(target, false);
            Directions dodgeDirections = Directions.None;

            for (int i = 0; i < 4; ++i)
            {
                Directions direction = (Directions)(1 << i);

                if (skill.Scope is not SkillScopes.Creature
                    && target.Area.Project(direction).Overlaps(affectedCoords))
                {
                    continue;
                }

                if (!grid.CanTravelFromArea(target.Area, direction))
                {
                    continue;
                }

                dodgeDirections |= direction;
            }

            if (dodgeDirections is Directions.None)
            {
                return false;
            }

            dodgeDirection = Rand.Direction(dodgeDirections);
            dodgeArea = target.Area.Project(dodgeDirection);

            return true;
        }

        bool DetermineBlock()
        {
            if (!skill.IsBlockable)
            {
                return false;
            }

            if (skill.IsMagic
                && target.Character.Archetype is not CharacterArchetypes.Magi)
            {
                return false;
            }

            if (skill.Range > 1
                && target.Character.Archetype is not CharacterArchetypes.Defender and not CharacterArchetypes.Magi)
            {
                return false;
            }

            return Rand.RollUnder(target.Character.Stats.BlockChance);
        }

        void DeterminePush(out Directions pushDirection, out Area pushArea)
        {
            pushDirection = Directions.None;
            pushArea = default;

            if (skill.ValuePush == 0)
            {
                return;
            }

            switch (skill.Scope)
            {
                case SkillScopes.Self:
                case SkillScopes.Creature:
                case SkillScopes.Line:
                case SkillScopes.FirstInLine:
                case SkillScopes.AnimeLine:
                case SkillScopes.FrontBack:
                case SkillScopes.Charge:
                {
                    pushDirection = CombatHelpers.CalculateFacing(user, target);
                } break;

                case SkillScopes.Area:
                {
                    var closestPoint = Helpers.ClosestPoint(target.Area, affectedCoords);
                    pushDirection = CombatHelpers.CalculateFacing(closestPoint, target.Area.ClosestPoint(closestPoint));
                } break;
            }

            if (pushDirection is Directions.None)
            {
                return;
            }

            runner.RefreshAreasBlocked(target, false);
            pushArea = target.Area;
            bool pushedAny = false;

            for (int i = 0; i < skill.ValuePush; ++i)
            {
                if (!grid.CanTravelFromArea(pushArea, pushDirection))
                {
                    break;
                }

                pushedAny = true;
                pushArea = pushArea.Project(pushDirection);
            }

            if (!pushedAny)
            {
                pushDirection = Directions.None;
            }
        }

        int CalculateValue(ref bool wasBlocked)
        {
            int value = Math.Max(1, wasCrit
                ? skill.ValueMax + Rand.Roll(1, skill.ValueMax - skill.ValueMin)
                : Rand.Roll(skill.ValueMin, skill.ValueMax));

            user.ConditionManager.OnCalculateOutgoingSkillValue(skill, ref value);
            target.ConditionManager.OnCalculateIncomingSkillValue(skill, ref value);
            value = Math.Max(1, value);

            if (skill.IsBlockable)
            {
                int blockedValue = (int)Math.Max(1, wasBlocked ? value * 0.5f : value);
                wasBlocked &= target.Character.Stats.Health - blockedValue > 0;

                return wasBlocked ? blockedValue : value;
            }

            return value;
        }
    }
}
