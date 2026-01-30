using RPG.Characters;

namespace RPG.Dialogue;

internal readonly struct DialogueBlock
{
    public enum TitleColorPresets
    {
        Ally,
        Enemy,
    }

    public readonly string Title;
    public readonly string? Bust;
    public readonly TitleColorPresets TitleColorPreset;
    public readonly string[] Messages;

    public DialogueBlock(string name, string bust, TitleColorPresets colorPreset, params string[] messages)
    {
        Title = name;
        TitleColorPreset = colorPreset;
        Bust = $"Materials/Busts/{bust}";
        Messages = messages;
    }

    public DialogueBlock(CharacterData character, bool ally, params string[] messages)
    {
        Title = character.Name;
        TitleColorPreset = ally ? TitleColorPresets.Ally : TitleColorPresets.Enemy;
        Bust = character.BustName;
        Messages = messages;
    }
}
