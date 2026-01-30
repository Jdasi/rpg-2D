
namespace RPG.Core.JobManagement;

internal enum JobHandle : uint
{
    Invalid = 0,
}

[Flags]
internal enum JobFlags
{
    None = 0,

    Scaled = Bits.Bit0,
    Sequential = Bits.Bit1,
}
