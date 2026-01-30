using RPG.Skills;

namespace RPG.Combat.Conditions.Types;

internal class Condition_Perseverance : CombatCondition
{
    public override CombatConditionIds Id => CombatConditionIds.Perseverance;
    public override CombatConditionTickTiming TickTiming => CombatConditionTickTiming.StartOfPhase;
    public override bool IsHarmful => false;

    public override void OnCalculateIncomingSkillValue(SkillConfig skill, ref int value)
    {
        if (skill.LifeEffectId is not LifeEffectIds.Damage)
        {
            return;
        }

        value -= 1;
    }
}
