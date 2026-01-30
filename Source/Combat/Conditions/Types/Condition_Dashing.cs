using RPG.Combat.Participants;

namespace RPG.Combat.Conditions.Types;

internal class Condition_Dashing : CombatCondition
{
    public override CombatConditionIds Id => CombatConditionIds.Dashing;
    public override CombatConditionTickTiming TickTiming => CombatConditionTickTiming.EndOfPhase;
    public override bool IsHarmful => false;

    public override void OnStart(CombatParticipant participant)
    {
        participant.AdjustMovement(participant.Character.Stats.Speed);
    }
}
