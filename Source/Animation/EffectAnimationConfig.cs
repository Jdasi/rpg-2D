using Aleya.Gfx;
using Aleya.Serialization;
using RPG.Core;
using System.Numerics;

namespace RPG.Animation;

public class EffectAnimationConfig
{
    public Material Material { get; }
    public Vector2 Dimensions { get; }
    public Vector2 SpriteSize { get; }
    public Vector2 Fudge { get; }
    public float Scale { get; }
    public int StartFrame { get; }
    public int EndFrame { get; }
    public float Rate { get; }
    public bool Loop { get; }
    public AnimationEventConfig[]? Events { get; }

    public EffectAnimationConfig(PropertyTree ptree)
    {
        var dict = ptree.AsDictionary();

        Material = new Material($"Materials/Fx/{ptree["Texture"].AsString()}");
        Dimensions = Material.GetTexture(0)!.Dimensions;
        SpriteSize = new Vector2(ptree["SpriteX"].AsInt32(), ptree["SpriteY"].AsInt32());
        Fudge = new Vector2(ptree["FudgeX"].AsFloat(), ptree["FudgeY"].AsFloat());
        Scale = ptree["Scale"].AsFloat();
        StartFrame = ptree["StartFrame"].AsInt32();
        EndFrame = ptree["EndFrame"].AsInt32();
        Rate = ptree["Rate"].AsFloat();
        Loop = dict.GetValueOrDefault("Loop")?.AsBoolean() ?? false;

        if (dict.TryGetValue("Events", out var ptreeEvents))
        {
            var events = ptreeEvents.AsArray();
            Events = new AnimationEventConfig[events.Count];

            for (int i = 0; i < events.Count; ++i)
            {
                AnimationEventConfig config = new(ptreeEvents[i]);
                Events[i] = config;
            }
        }
    }
}
