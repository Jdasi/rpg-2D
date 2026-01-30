
namespace RPG.Characters;

internal class MobData : CharacterData
{
    public string Id { get; }

    public MobData(string id, MobConfig config)
        : base(config)
    {
        Id = id;
    }
}
