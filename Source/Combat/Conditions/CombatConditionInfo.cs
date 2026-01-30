
namespace RPG.Combat.Conditions;

public class CombatConditionInfo
{
    public readonly CombatConditionIds Id;
    public readonly int Duration;

    public CombatConditionInfo(CombatConditionIds id, int duration)
    {
        Id = id;
        Duration = duration;
    }
}

public class RemoveCombatConditionInfo
{
    public readonly bool PickRandom;
    public readonly CombatConditionIds[] Conditions;

    public RemoveCombatConditionInfo(bool pickRandom, CombatConditionIds[] ids)
    {
        PickRandom = pickRandom;
        Conditions = ids;
    }
}

public class ApplyCombatConditionInfo
{
    public readonly bool PickRandom;
    public readonly CombatConditionInfo[] Conditions;

    public ApplyCombatConditionInfo(bool pickRandom, CombatConditionInfo[] infos)
    {
        PickRandom = pickRandom;
        Conditions = infos;
    }
}
