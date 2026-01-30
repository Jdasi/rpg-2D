using RPG.Combat.Participants;
using RPG.Skills;

namespace RPG.Combat.Conditions.Types;

internal class Condition_Cursed : CombatCondition
{
    public override CombatConditionIds Id => CombatConditionIds.Cursed;
    public override CombatConditionTickTiming TickTiming => CombatConditionTickTiming.EndOfPhase;
    public override bool IsHarmful => true;

    public override void OnStart(CombatParticipant participant)
    {
        participant.Character.Stats.MaxTP.AddTotal(-25);
    }

    public override void OnEnd(CombatParticipant participant)
    {
        participant.Character.Stats.MaxTP.AddTotal(-25);
    }

    public override void OnCalculateIncomingSkillValue(SkillConfig skill, ref int value)
    {
        if (skill.LifeEffectId is not LifeEffectIds.Damage)
        {
            return;
        }

        value += 2;
    }
}
