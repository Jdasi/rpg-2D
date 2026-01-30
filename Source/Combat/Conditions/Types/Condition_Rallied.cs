
namespace RPG.Combat.Conditions.Types;

internal class Condition_Rallied : CombatCondition
{
    public override CombatConditionIds Id => CombatConditionIds.Rallied;
    public override CombatConditionTickTiming TickTiming => CombatConditionTickTiming.EndOfPhase;
    public override bool IsHarmful => false;
}
