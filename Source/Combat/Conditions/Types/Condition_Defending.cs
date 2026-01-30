using RPG.Combat.Participants;

namespace RPG.Combat.Conditions.Types;

internal class Condition_Defending : CombatCondition
{
    public override CombatConditionIds Id => CombatConditionIds.Defending;
    public override CombatConditionTickTiming TickTiming => CombatConditionTickTiming.StartOfPhase;
    public override bool IsHarmful => false;

    public override void OnStart(CombatParticipant participant)
    {
        participant.Character.Stats.BlockChance.AddTotal(100);
    }

    public override void OnEnd(CombatParticipant participant)
    {
        participant.Character.Stats.BlockChance.RemoveTotal(100);
    }
}
