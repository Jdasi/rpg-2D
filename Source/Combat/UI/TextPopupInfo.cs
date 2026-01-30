using Aleya;
using System.Diagnostics.CodeAnalysis;

namespace RPG.Combat.UI;

/// <summary>
/// The higher the better.
/// </summary>
internal enum TextPopupPriorities : byte
{
    ConditionRemove,
    ConditionAdd,
    Damage,
}

internal struct TextPopupInfo
{
    [NotNull] public string? Text { get; init; } = null;
    public Color4f Color { get; init; } = Color4f.White;
    public TextPopupPriorities Priority { get; init; }

    public TextPopupInfo() { }
}
