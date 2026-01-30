using Aleya.Gfx;
using Aleya.Resources;
using Aleya.Serialization;
using RPG.Core;
using System.Numerics;

namespace RPG.Combat.Participants;

internal class VisualBattlerConfig
{
    public Material Material { get; }
    public Atlas Atlas { get; }
    public BattlerAnimationSetConfig AnimationSet { get; }
    public Vector2 SpriteSize { get; }
    public Vector2 SpriteFudge { get; }
    public Vector2 HealthFudge { get; }

    public VisualBattlerConfig(PropertyTree ptree, AssetRequestSources source)
    {
        Material = new Material($"Materials/Battlers/{ptree["Texture"].AsString()}");
        SpriteSize = new Vector2(ptree["SpriteX"].AsInt32(), ptree["SpriteY"].AsInt32());

        Atlas = new Atlas(Material.GetTexture(0)!.Dimensions, SpriteSize);
        SpriteFudge = new Vector2(ptree["FudgeX"].AsFloat(), ptree["FudgeY"].AsFloat());
        HealthFudge = new Vector2(ptree["HealthFudgeX"].AsFloat(), ptree["HealthFudgeY"].AsFloat());
        AnimationSet = AssetManager.LoadBattlerAnimationSetConfig(ptree["AnimationSet"].AsString(), source);
    }
}
