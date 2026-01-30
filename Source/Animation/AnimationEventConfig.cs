using Aleya.Serialization;
using RPG.Core;

namespace RPG.Animation;

public class AnimationEventConfig
{
    public AnimationEventIds EventId { get; }
    public int[] Frames { get; }
    public PropertyTree? Param1 { get; }
    public PropertyTree? Param2 { get; }

    public AnimationEventConfig(PropertyTree ptree)
    {
        var dict = ptree.AsDictionary();

        Frames = Helpers.ParseStringFrames(ptree["Frames"].AsString());
        EventId = Enum.Parse<AnimationEventIds>(ptree["Name"].AsString());
        Param1 = dict.GetValueOrDefault("Param1");
        Param2 = dict.GetValueOrDefault("Param2");
    }
}
