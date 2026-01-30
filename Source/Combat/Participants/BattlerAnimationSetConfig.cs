using Aleya.Serialization;
using RPG.Animation;
using System.Diagnostics.CodeAnalysis;

namespace RPG.Combat.Participants;

internal class BattlerAnimationSetConfig
{
    public float MoveSpeed { get; }
    public float DodgeSpeed { get; }
    public BattlerAnimationConfig[] Animations { get; }

    public BattlerAnimationSetConfig(PropertyTree ptree)
    {
        var dict = ptree.AsDictionary();

        MoveSpeed = dict.GetValueOrDefault("MoveSpeed")?.AsFloat() ?? 0;
        DodgeSpeed = dict.GetValueOrDefault("DodgeSpeed")?.AsFloat() ?? 0;

        var ptreeAnimations = ptree["Animations"].AsArray();
        Animations = new BattlerAnimationConfig[ptreeAnimations.Count];

        for (int i = 0; i < ptreeAnimations.Count; ++i)
        {
            Animations[i] = new BattlerAnimationConfig(ptreeAnimations[i]);
        }
    }

    public bool TryGetAnimationConfig(AnimationIds id, [NotNullWhen(returnValue: true)] out BattlerAnimationConfig? data)
    {
        if (id is not AnimationIds.Invalid)
        {
            for (int i = 0; i < Animations.Length; ++i)
            {
                if (Animations[i].Id != id)
                {
                    continue;
                }

                data = Animations[i];
                return true;
            }
        }

        data = null;
        return false;
    }
}
