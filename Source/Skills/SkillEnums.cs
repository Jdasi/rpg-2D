
namespace RPG.Skills;

public enum SkillIds : byte
{
    Invalid = 0,

    Focus,
    Defend,
    Dash,

    Bash,
    Stab,
    ShootBow,
    TherenBow,
    Strike,
    Slash,
    Rebuke,
    MagicBurstArrow,
    Rally,
    HealingSurge,
    GuardBreak,
}

public enum SkillScopes
{
    Invalid = 0,

    /// <summary> Target all creatures in a square area centered on the user. </summary>
    Self,

    /// <summary> Target a single creature. </summary>
    Creature,

    /// <summary> Target all creatures in a square area. </summary>
    Area,

    /// <summary> Target all creatures in a line. </summary>
    Line,

    /// <summary> Target the first creature in a line. </summary>
    FirstInLine,

    /// <summary> Target all creatures in a line and appear on the other side. </summary>
    AnimeLine,

    /// <summary> Target all creatures in line in front and behind the user. </summary>
    FrontBack,

    /// <summary> Move in a line and target the first creature in the path. </summary>
    Charge,

    /// <summary> Create a creature. </summary>
    Summon,

    /// <summary> Appear in an empty area. </summary>
    Teleport,
}

public enum LifeEffectIds
{
    Invalid = 0,

    Damage,
    Heal,
}
