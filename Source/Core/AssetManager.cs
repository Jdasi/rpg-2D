using Aleya.Platform;
using Aleya.Serialization;
using RPG.Animation;
using RPG.Characters;
using RPG.Combat.Participants;
using RPG.Combat.Scenarios;
using RPG.Skills;

namespace RPG.Core;

[Flags]
public enum AssetRequestSources
{
    None = 0,

    Game = Bits.Bit0,
    Combat = Bits.Bit1,
}

internal static class AssetManager
{
    private class TrackedAsset<T> where T : class
    {
        public T Asset { get; }
        public Bitset<AssetRequestSources> ActiveRequests;

        public TrackedAsset(T asset, AssetRequestSources layer)
        {
            Asset = asset;
            ActiveRequests.Set(layer, true);
        }
    }

    private static Dictionary<string, TrackedAsset<MobConfig>>? _enemyConfigs;
    private static Dictionary<string, TrackedAsset<SkillConfig>>? _skillConfigs;
    private static Dictionary<string, TrackedAsset<VisualBattlerConfig>>? _battlerConfigs;
    private static Dictionary<string, TrackedAsset<BattlerAnimationSetConfig>>? _battlerAnimationSetConfigs;
    private static Dictionary<string, TrackedAsset<EffectAnimationConfig>>? _effectAnimationConfigs;

    private static readonly Dictionary<Type, Func<PropertyTree, AssetRequestSources, object>> _configFactories = new()
    {
        { typeof(CharacterConfig), (ptree, source) => new CharacterConfig(ptree, source) },
        { typeof(MobConfig), (ptree, source) => new MobConfig(ptree, source) },
        { typeof(VisualBattlerConfig), (ptree, source) => new VisualBattlerConfig(ptree, source) },
        { typeof(BattlerAnimationSetConfig), (ptree, source) => new BattlerAnimationSetConfig(ptree) },
        { typeof(EffectAnimationConfig), (ptree, source) => new EffectAnimationConfig(ptree) },
        { typeof(CombatScenarioConfig), (ptree, source) => new CombatScenarioConfig(ptree) },
    };

    public static ActorData CreateActorData(ActorIds id, AssetRequestSources source)
    {
        return new ActorData(id, Get<CharacterConfig>($"Configs/Actors/{id}.xml", source));
    }

    public static MobData CreateMobData(string name, AssetRequestSources source)
    {
        return new MobData(name, GetOrAdd($"Configs/Mobs/{name}.xml", ref _enemyConfigs, source));
    }

    public static SkillConfig LoadSkill(string name, AssetRequestSources source)
    {
        _skillConfigs ??= [];

        if (!_skillConfigs.TryGetValue(name, out var elem))
        {
            Log.Line(LogChannel.AssetManager, $"LoadSkill({source}) - creating a new instance for key: {name}");

            var skill = SkillDefinitions.Get(Enum.Parse<SkillIds>(name), source);
            elem = new TrackedAsset<SkillConfig>(skill, source);

            _skillConfigs[name] = elem;
        }
        else
        {
            Log.Line(LogChannel.AssetManager, $"LoadSkill({source}) - found an existing instance for key: {name}");
            elem.ActiveRequests.Set(source, true);
        }

        return elem.Asset;
    }

    public static VisualBattlerConfig LoadBattlerConfig(string name, AssetRequestSources source)
    {
        return GetOrAdd($"Configs/Battlers/{name}.xml", ref _battlerConfigs, source);
    }

    public static BattlerAnimationSetConfig LoadBattlerAnimationSetConfig(string name, AssetRequestSources source)
    {
        return GetOrAdd($"Configs/BattlerAnimationSets/{name}.xml", ref _battlerAnimationSetConfigs, source);
    }

    public static EffectAnimationConfig LoadEffectAnimationConfig(string name, AssetRequestSources source)
    {
        return GetOrAdd($"Configs/EffectAnimations/{name}.xml", ref _effectAnimationConfigs, source);
    }

    public static CombatScenarioConfig LoadCombatScenarioConfig(string name, AssetRequestSources source)
    {
        return Get<CombatScenarioConfig>($"Configs/Scenarios/{name}.xml", source);
    }

    public static void Flush(AssetRequestSources source)
    {
        Flush(source, ref _enemyConfigs);
        Flush(source, ref _skillConfigs);
        Flush(source, ref _battlerConfigs);
        Flush(source, ref _battlerAnimationSetConfigs);
        Flush(source, ref _effectAnimationConfigs);
    }

    private static T GetOrAdd<T>(string key, ref Dictionary<string, TrackedAsset<T>>? dict, AssetRequestSources source) where T : class
    {
        if (dict != null
            && dict.TryGetValue(key, out var trackedAsset))
        {
            Log.Line(LogChannel.AssetManager, $"GetOrAdd<{typeof(T).Name}>({source}) - found an existing instance for key: {key}");
            trackedAsset.ActiveRequests.Set(source, true);
            return trackedAsset.Asset;
        }

        dict ??= [];
        dict[key] = trackedAsset = new TrackedAsset<T>(Get<T>(key, source), source);

        return trackedAsset.Asset;
    }

    private static T Get<T>(string key, AssetRequestSources source = default) where T : class
    {
        _configFactories.TryGetValue(typeof(T), out var factory);

        Log.Assert(factory != null, LogChannel.AssetManager, $"Get<{typeof(T).Name}>({source}) - no factory found");
        Log.Assert(VirtualFileSystem.Instance.Exists(key), LogChannel.AssetManager, $"Get<{typeof(T).Name}>({source}) - no file found for key: {key}");

        Log.Line(LogChannel.AssetManager, $"Get<{typeof(T).Name}>({source}) - creating a new instance for key: {key}");
        return (T)factory.Invoke(XmlSerializer.FromXml(VirtualFileSystem.Instance.Open(key)), source);
    }

    private static void Flush<T>(AssetRequestSources source, ref Dictionary<string, TrackedAsset<T>>? dict) where T : class
    {
        if (dict == null)
        {
            return;
        }

        List<string>? keysToRemove = null;
        int dictCount = dict.Count;

        foreach (var elem in dict)
        {
            elem.Value.ActiveRequests.Set(source, false);

            if (elem.Value.ActiveRequests.IsAnySet())
            {
                continue;
            }

            if (dictCount == 1
                ||
                (keysToRemove != null
                && keysToRemove.Count + 1 == dictCount))
            {
                Log.Line(LogChannel.AssetManager, $"Flush<{typeof(T).Name}>({source}) - removing all items from dict (size: {dictCount} -> 0)");
                dict = null;
                return;
            }

            keysToRemove ??= [];
            keysToRemove.Add(elem.Key);
        }

        if (keysToRemove == null)
        {
            Log.Line(LogChannel.AssetManager, $"Flush<{typeof(T).Name}>({source}) - no items to remove from dict (size: {dictCount})");
            return;
        }

        Log.Line(LogChannel.AssetManager, $"Flush<{typeof(T).Name}>({source}) - removing {keysToRemove.Count} items from dict (size: {dictCount} -> {dictCount - keysToRemove.Count})");
        foreach (var key in keysToRemove)
        {
            dict.Remove(key);
        }
    }
}
