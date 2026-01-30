using RPG.Combat.Conditions.Types;
using RPG.Core;

namespace RPG.Combat.Conditions;

internal static class CombatConditionFactory
{
    public static CombatCondition Create(CombatConditionIds id, int duration)
    {
        CombatCondition? condition = id switch
        {
            CombatConditionIds.Blessed        => new Condition_Blessed(),
            CombatConditionIds.Cursed         => new Condition_Cursed(),
            CombatConditionIds.Dashing        => new Condition_Dashing(),
            CombatConditionIds.Defending      => new Condition_Defending(),
            CombatConditionIds.DivineFavor    => new Condition_DivineFavor(),
            CombatConditionIds.Exposed        => new Condition_Exposed(),
            CombatConditionIds.Perseverance   => new Condition_Perseverance(),
            CombatConditionIds.Slowed         => new Condition_Slowed(),
            CombatConditionIds.Weakened       => new Condition_Weakened(),
            CombatConditionIds.Rallied        => new Condition_Rallied(),
            _ => null,
        };

        Log.Assert(condition != null, LogChannel.CombatConditionManager, $"Create - no type found for id: {id}");
        condition.Refresh(duration);
        return condition;
    }
}
