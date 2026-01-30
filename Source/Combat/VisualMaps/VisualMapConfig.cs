using Aleya.Serialization;

namespace RPG.Combat.VisualMaps;

internal class VisualMapConfig
{
    public string Material { get; }
    public float Scale { get; }
    public float FudgeX { get; }
    public float FudgeY { get; }
    public float PanLimitX { get; }
    public float PanLimitY { get; }

    /* This could be fleshed out with..
     * - Weather
     * - Lighting
     * - Ambient Sound
    */

    public VisualMapConfig(PropertyTree ptree)
    {
        var dict = ptree.AsDictionary();

        Material = ptree[nameof(Material)].AsString();
        Scale = dict.GetValueOrDefault(nameof(Scale))?.AsFloat() ?? 0;
        FudgeX = dict.GetValueOrDefault(nameof(FudgeX))?.AsFloat() ?? 0;
        FudgeY = dict.GetValueOrDefault(nameof(FudgeY))?.AsFloat() ?? 0;
        PanLimitX = dict.GetValueOrDefault(nameof(PanLimitX))?.AsFloat() ?? 0;
        PanLimitY = dict.GetValueOrDefault(nameof(PanLimitY))?.AsFloat() ?? 0;
    }
}
