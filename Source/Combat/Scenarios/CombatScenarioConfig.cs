using Aleya.Math;
using Aleya.Serialization;
using RPG.Combat.VisualMaps;
using RPG.Core;

namespace RPG.Combat.Scenarios;

internal class CombatScenarioConfig
{
    internal readonly struct UnitSpawnConfig
    {
        public string MobId { get; init; }
        public CombatSide Side { get; init; }
        public Vector2i Coord { get; init; }
        public Directions Facing { get; init; }
    }

    public Vector2i MapSize { get; }
    public string? ScriptName { get; }
    public VisualMapConfig VisualMapConfig { get; }

    public readonly UnitSpawnConfig[]? PartySpawns;
    public readonly UnitSpawnConfig[]? MobSpawns;

    public CombatScenarioConfig(PropertyTree ptree)
    {
        MapSize = new Vector2i(ptree["SizeX"].AsInt32(), ptree["SizeY"].AsInt32());
        VisualMapConfig = new VisualMapConfig(ptree["VisualConfig"]);

        var dict = ptree.AsDictionary();

        if (dict.TryGetValue("Script", out var ptreeScript))
        {
            ScriptName = ptreeScript.AsString();
        }

        if (dict.TryGetValue("PartySpawns", out var ptreeSpawns))
        {
            EnumerateSpawns(ref PartySpawns, ptreeSpawns.AsArray());
        }

        if (dict.TryGetValue("MobSpawns", out ptreeSpawns))
        {
            EnumerateSpawns(ref MobSpawns, ptreeSpawns.AsArray());
        }
    }

    private void EnumerateSpawns(ref UnitSpawnConfig[]? targetArray, List<PropertyTree> ptreeArray)
    {
        targetArray = new UnitSpawnConfig[ptreeArray.Count];

        for (int i = 0; i < ptreeArray.Count; ++i)
        {
            var dict = ptreeArray[i].AsDictionary();

            targetArray[i] = new UnitSpawnConfig
            {
                MobId = dict.GetValueOrDefault("MobId")?.AsString() ?? string.Empty,
                Side = Enum.Parse<CombatSide>(dict.GetValueOrDefault("Side")?.AsString() ?? CombatSide.Invalid.ToString()),
                Coord = new Vector2i(dict["CoordX"].AsInt32(), dict["CoordY"].AsInt32()),
                Facing = Enum.Parse<Directions>(dict.GetValueOrDefault("Facing")?.AsString() ?? Directions.Down.ToString()),
            };
        }
    }
}
