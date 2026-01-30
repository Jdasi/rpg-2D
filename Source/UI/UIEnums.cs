using RPG.Core;

namespace RPG.UI;

[Flags]
internal enum UICreateLayerFlags
{
    None = 0,

    StartDisabled = Bits.Bit0,
    KeepOnTop = Bits.Bit1,
}

internal enum UILayerActivationFlags
{
    None = 0,

    SendToBack = Bits.Bit0,
}
