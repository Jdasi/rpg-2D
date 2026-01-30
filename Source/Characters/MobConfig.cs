using Aleya.Serialization;
using RPG.Core;

namespace RPG.Characters;

internal class MobConfig : CharacterConfig
{
    public MobConfig(PropertyTree ptree, AssetRequestSources source)
        : base(ptree, source)
    {
    }
}
