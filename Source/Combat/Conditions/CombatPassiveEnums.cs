
namespace RPG.Combat.Conditions;

public enum CombatConditionIds
{
    Invalid = 0,

    Downed,
    Defending,
    Dashing,
    Perseverance,
    Exposed,
    Blessed,
    Cursed,
    DivineFavor,
    Inspired,
    Dazed,
    Burning,
    Poisoned,
    Blinded,
    Slowed,
    Weakened,
    Rallied,
}

internal enum CombatConditionTickTiming
{
    StartOfPhase,
    EndOfPhase,
}
