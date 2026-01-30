using Aleya.Serialization;
using RPG.Animation;
using RPG.Core;

namespace RPG.Combat.Participants;

internal class BattlerAnimationConfig
{
    public AnimationIds Id { get; }
    public int[] DownFrames { get; }
    public int[] RightFrames { get; }
    public float Rate { get; }
    public bool Loop { get; }
    public AnimationEventConfig[]? Events { get; }

    public BattlerAnimationConfig(PropertyTree ptree)
    {
        var dict = ptree.AsDictionary();

        dict.TryGetValue("Id", out var val);
        Log.Assert(val != null, LogChannel.Assets, $"[BattlerAnimationConfig] Ctor - id not found");
        Id = Enum.Parse<AnimationIds>(val.AsString());
        Loop = dict.GetValueOrDefault("Loop")?.AsBoolean() ?? false;

        dict.TryGetValue("DownFrames", out var frames);
        Log.Assert(frames != null, LogChannel.Assets, $"[BattlerAnimationConfig] Ctor - invalid down frames for id: {Id}");
        DownFrames = GenerateSequence(frames.AsString());

        dict.TryGetValue("RightFrames", out frames);
        Log.Assert(frames != null, LogChannel.Assets, $"[BattlerAnimationConfig] Ctor - invalid right frames for id: {Id}");
        RightFrames = GenerateSequence(frames.AsString());

        if (dict.TryGetValue("Rate", out val))
        {
            Rate = val.AsFloat();
        }

        if (dict.TryGetValue("Events", out val))
        {
            var ptreeEvents = val.AsArray();
            Events = new AnimationEventConfig[ptreeEvents.Count];

            for (int i = 0; i < ptreeEvents.Count; ++i)
            {
                AnimationEventConfig config = new(ptreeEvents[i]);
                Events[i] = config;
            }
        }
    }

    private static int[] GenerateSequence(string rawFrames)
    {
        const char SINGLE_FRAME_NOTATION = ',';
        const string RANGE_FRAME_NOTATION = "..";

        List<int> frames = new();

        // Split by comma to get individual frame specifications
        string[] frameSpecs = rawFrames.Split(SINGLE_FRAME_NOTATION);

        foreach (string frameSpec in frameSpecs)
        {
            if (frameSpec.Contains(RANGE_FRAME_NOTATION))
            {
                // Handle range notation
                string[] rangeParts = frameSpec.Split(RANGE_FRAME_NOTATION);
                if (rangeParts.Length == 2 && int.TryParse(rangeParts[0], out int startRange) && int.TryParse(rangeParts[1], out int endRange))
                {
                    int step = startRange > endRange ? -1 : 1;

                    for (int i = startRange; i != endRange + step; i += step)
                    {
                        frames.Add(i);
                    }
                }
            }
            else
            {
                // Handle single frame notation
                if (int.TryParse(frameSpec, out int singleFrame))
                {
                    frames.Add(singleFrame);
                }
            }
        }

        return frames.ToArray();
    }
}
