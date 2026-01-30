using RPG.Combat.Participants;
using RPG.Skills;

namespace RPG.Combat.Conditions;

internal abstract class CombatCondition
{
    public abstract CombatConditionIds Id { get; }
    public abstract CombatConditionTickTiming TickTiming { get; }
    public abstract bool IsHarmful { get; }
    public int Duration { get; private set; }
    public bool HasExpired { get; protected set; }

    public void Refresh(int duration)
    {
        Duration = Math.Max(duration, Duration);
    }

    public void Tick(CombatParticipant participant)
    {
        HasExpired = --Duration <= 0;
        OnTick(participant);
    }

    public virtual void OnStart(CombatParticipant participant) { }
    public virtual void OnEnd(CombatParticipant participant) { }
    public virtual void OnSkillPerformed(SkillConfig config) { }
    public virtual void OnCalculateOutgoingSkillValue(SkillConfig skill, ref int value) { }
    public virtual void OnCalculateIncomingSkillValue(SkillConfig skill, ref int value) { }

    protected virtual void OnTick(CombatParticipant participant) { }
}
