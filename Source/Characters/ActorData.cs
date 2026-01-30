
namespace RPG.Characters;

internal class ActorData : CharacterData
{
    public ActorIds Id { get; }

    public ActorData(ActorIds id, CharacterConfig config)
        : base(config)
    {
        Id = id;
    }
}
