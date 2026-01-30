
namespace RPG.Core;

internal enum Directions
{
    None = 0,

    Up = Bits.Bit0,
    Down = Bits.Bit1,
    Left = Bits.Bit2,
    Right = Bits.Bit3,

    UpLeft = Bits.Bit4,
    UpRight = Bits.Bit5,
    DownLeft = Bits.Bit6,
    DownRight = Bits.Bit7,

    Orthogonal = Up | Down | Left | Right,
    Diagonal = UpLeft | UpRight | DownLeft | DownRight,
    All = Orthogonal | Diagonal,
}
