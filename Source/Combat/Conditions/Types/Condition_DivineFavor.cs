using RPG.Combat.Participants;
using RPG.Skills;

namespace RPG.Combat.Conditions.Types;

internal class Condition_DivineFavor : CombatCondition
{
    public override CombatConditionIds Id => CombatConditionIds.DivineFavor;
    public override CombatConditionTickTiming TickTiming => CombatConditionTickTiming.EndOfPhase;
    public override bool IsHarmful => false;

    public override void OnStart(CombatParticipant participant)
    {
        participant.Character.Stats.CritChance.AddTotal(100);
    }

    public override void OnEnd(CombatParticipant participant)
    {
        participant.Character.Stats.CritChance.AddTotal(100);
    }

    public override void OnSkillPerformed(SkillConfig skill)
    {
        if (skill.LifeEffectId is not LifeEffectIds.Damage)
        {
            return;
        }

        HasExpired = true;
    }
}
