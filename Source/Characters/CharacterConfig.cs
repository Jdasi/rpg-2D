using Aleya.Serialization;
using RPG.Core;
using RPG.Skills;

namespace RPG.Characters;

internal class CharacterConfig
{
    public string Name { get; }
    public string? PortraitName { get; }
    public string? BustName { get; }
    public string BattlerConfigName { get; }
    public StatBlock BaseStats { get; }
    public SkillConfig BasicAttack { get; }
    public SkillConfig[]? Skills { get; }
    public CharacterArchetypes Archetype { get; }

    public CharacterConfig(PropertyTree ptree, AssetRequestSources source)
    {
        var dict = ptree.AsDictionary();

        Name = ptree["Name"].AsString();
        PortraitName = dict.GetValueOrDefault("Portrait")?.AsString() ?? null;
        BattlerConfigName = ptree["BattlerConfig"].AsString();
        BasicAttack = AssetManager.LoadSkill(ptree["BasicAttack"].AsString(), source);

        if (dict.TryGetValue("Bust", out var ptreeElem))
        {
            BustName = $"Materials/Busts/{ptreeElem.AsString()}";
        }

        if (dict.TryGetValue("Skills", out ptreeElem))
        {
            var ptreeSkillsArr = ptreeElem.AsArray();
            Skills = new SkillConfig[ptreeSkillsArr.Count];

            for (int i = 0; i < ptreeSkillsArr.Count; ++i)
            {
                Skills[i] = AssetManager.LoadSkill(ptreeSkillsArr[i]["Name"].AsString(), source);
            }
        }

        var statsDict = ptree["Stats"].AsDictionary();
        BaseStats = new StatBlock
        {
            MaxHP = statsDict["MaxHP"].AsInt32(),
            Speed = statsDict["Speed"].AsInt32(),
            Size = statsDict["Size"].AsInt32(),

            CritChance = statsDict.GetValueOrDefault("CritChance")?.AsInt32() ?? 0,
            DodgeChance = statsDict.GetValueOrDefault("DodgeChance")?.AsInt32() ?? 0,
            BlockChance = statsDict.GetValueOrDefault("BlockChance")?.AsInt32() ?? 0,
        };

        if (dict.TryGetValue("Archetype", out ptreeElem)
            && Enum.TryParse<CharacterArchetypes>(ptreeElem.AsString(), out var archetype))
        {
            Archetype = archetype;
        }
    }
}
