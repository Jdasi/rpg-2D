using RPG.Skills;

namespace RPG.Characters;

internal class CharacterData
{
    public string Name { get; }
    public string? PortraitName { get; }
    public string? BustName { get; }
    public string BattlerConfigName { get; }
    public int Size { get; }
    public ActiveStatBlock Stats { get; }
    public SkillConfig BasicAttack { get; }
    public CharacterSkillManager Skills { get; }
    public CharacterArchetypes Archetype { get; }

    protected CharacterData(CharacterConfig config)
    {
        Name = config.Name;
        PortraitName = config.PortraitName;
        BustName = config.BustName;
        BattlerConfigName = config.BattlerConfigName;
        Size = config.BaseStats.Size;
        Stats = config.BaseStats.CreateActiveStats();
        BasicAttack = config.BasicAttack;
        Skills = new CharacterSkillManager(config.Skills ?? []);
        Archetype = config.Archetype;

        // temp until save data works
        for (int i = 0; i < 8; ++i)
        {
            Skills.SetUnlocked(i, true);
            Skills.SetActive(i, true);
        }
    }

    public void Init()
    {
        Stats.ResetHealth();
        Skills.ClearCooldowns();
    }

    public override string ToString() => Name;
}
