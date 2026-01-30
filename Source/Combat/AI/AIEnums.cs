using RPG.Core;

namespace RPG.Combat.AI;

[Flags]
internal enum NodeFlags
{
    None = 0,

    /// <summary> Permanently blocks movement and line of sight. E.g. wall or large rock. </summary>
    MajorObstacle = Bits.Bit0,

    /// <summary> Permanently blocks movement. E.g. hole or small rock </summary>
    MinorObstacle = Bits.Bit1,

    /// <summary> Temporarily blocks movement. E.g. occupied by an enemy unit. </summary>
    TempBlocked = Bits.Bit2,

    /// <summary> Temporarily blocks destination. E.g. occupied by a friendly unit, so passthrough is still possible. </summary>
    TempPartiallyBlocked = Bits.Bit3,
}

[Flags]
internal enum TravelFlags
{
    None = 0,

    Flying = Bits.Bit0,
    Ethereal = Bits.Bit1,
}
