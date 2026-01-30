using RPG.Combat.Participants;

namespace RPG.Combat.Conditions.Types;

internal class Condition_Slowed : CombatCondition
{
    public override CombatConditionIds Id => CombatConditionIds.Slowed;
    public override CombatConditionTickTiming TickTiming => CombatConditionTickTiming.StartOfPhase;
    public override bool IsHarmful => true;

    public override void OnStart(CombatParticipant participant)
    {
        participant.Character.Stats.Speed.AddFactor(0.5f);
        participant.AdjustMovement(-(participant.Movement / 2));
    }

    public override void OnEnd(CombatParticipant participant)
    {
        participant.Character.Stats.Speed.RemoveFactor(0.5f);
    }
}
