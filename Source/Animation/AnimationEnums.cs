
namespace RPG.Animation;

public enum AnimationIds
{
    Invalid = 0,

    Effect,
    Idle,
    Move,
    Attack,
    Flinch,
    Death,
    Dead,
    Block,
    Dodge,
    Spell,

    Special1,
    Special2,
    Special3,
    Special4,
    Special5,
    Special6,
    Special7,
    Special8,
}

public enum AnimationEventIds
{
    Invalid = 0,

    // public
    Sound,
    Step,
    Target,
    Hit,

    // internal
    Hold,
    Rewind,
}
