using RPG.Skills;

namespace RPG.Combat.Conditions.Types;

internal class Condition_Weakened : CombatCondition
{
    public override CombatConditionIds Id => CombatConditionIds.Weakened;
    public override CombatConditionTickTiming TickTiming => CombatConditionTickTiming.StartOfPhase;
    public override bool IsHarmful => true;

    public override void OnCalculateOutgoingSkillValue(SkillConfig skill, ref int value)
    {
        if (skill.LifeEffectId is not LifeEffectIds.Damage)
        {
            return;
        }

        value = (int)(value * 0.5f);
    }
}
