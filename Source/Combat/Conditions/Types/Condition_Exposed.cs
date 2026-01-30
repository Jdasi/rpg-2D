using RPG.Combat.Participants;
using RPG.Skills;

namespace RPG.Combat.Conditions.Types;

internal class Condition_Exposed : CombatCondition
{
    public override CombatConditionIds Id => CombatConditionIds.Exposed;
    public override CombatConditionTickTiming TickTiming => CombatConditionTickTiming.StartOfPhase;
    public override bool IsHarmful => true;

    public override void OnStart(CombatParticipant participant)
    {
        participant.Character.Stats.BlockChance.AddFactor(0);
    }

    public override void OnEnd(CombatParticipant participant)
    {
        participant.Character.Stats.BlockChance.RemoveFactor(0);
    }

    public override void OnCalculateIncomingSkillValue(SkillConfig skill, ref int value)
    {
        if (skill.LifeEffectId is not LifeEffectIds.Damage)
        {
            return;
        }

        value = (int)(value * 1.25f);
        HasExpired = true;
    }
}
