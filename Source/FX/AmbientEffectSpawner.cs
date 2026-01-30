using Aleya.Scene;
using RPG.Animation;
using RPG.Core;
using RPG.Core.Nodes;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;

namespace RPG.FX;

internal class AmbientEffectSpawnerSettings
{
    [NotNull] public Func<Vector2>? OriginGetter = null;
    [NotNull] public EffectAnimationConfig[]? Configs = null;
    public float BoundsWidth;
    public float BoundsHeight;
    public float MinDelay;
    public float MaxDelay;
    public int MaxEffects { get; init; }
}

internal class AmbientEffectSpawner
{
    public readonly AmbientEffectSpawnerSettings Settings;

    private readonly AnimatedSprite?[] _effects;
    private readonly SceneNode _root;

    private float _nextSpawnTime;
    private int _numEffects;

    public AmbientEffectSpawner(AmbientEffectSpawnerSettings settings)
    {
        Settings = settings;
        _effects = new AnimatedSprite?[settings.MaxEffects];
        _root = Application.SceneManager.CreateChildSceneNode("AmbientEffectSpawner");

        RefreshNextSpawnTime();
    }

    public void Cleanup()
    {
        if (_root.Parent == null)
        {
            return;
        }

        _root.DetachFromParent();
    }

    public void Update()
    {
        if (_root.Parent == null)
        {
            return;
        }

        int freeIndex = -1;

        for (int i = 0; i < _effects.Length; ++i)
        {
            var effect = _effects[i];

            if (effect == null)
            {
                if (freeIndex < 0)
                {
                    freeIndex = i;
                }

                continue;
            }

            effect.Update();

            if (!effect.IsRunning)
            {
                effect.DetachFromParent();
                _effects[i] = null;
                --_numEffects;

                if (freeIndex < 0)
                {
                    freeIndex = i;
                }
            }
        }

        if (Time.ScaledPlayTime < _nextSpawnTime)
        {
            return;
        }

        RefreshNextSpawnTime();

        if (_numEffects >= Settings.MaxEffects)
        {
            return;
        }

        EffectAnimationConfig randType = Settings.Configs[Rand.RollEx(0, Settings.Configs.Length)];
        float halfWidth = Settings.BoundsWidth / 2;
        float halfHeight = Settings.BoundsHeight / 2;

        Vector2 pos = new Vector2
        {
            X = Rand.Float(-halfWidth, halfWidth),
            Y = Rand.Float(-halfHeight, halfHeight),
        };

        if (Settings.OriginGetter != null)
        {
            pos += Settings.OriginGetter();
        }

        _effects[freeIndex] = AnimatedSprite.Instantiate(new AnimatedSpriteSettings()
        {
            Parent = _root,
            Animation = randType,
            Position = pos,
            ZOrder = ZOrdering.Calculate(pos.Y, ZOrdering.GAME_ENVIRONMENT),
            StartEnabled = true,
        });

        ++_numEffects;
    }

    private void RefreshNextSpawnTime()
    {
        _nextSpawnTime = Time.ScaledPlayTime + Rand.Float(Settings.MinDelay, Settings.MaxDelay);
    }
}
