using Aleya;
using Aleya.Gfx;
using Aleya.Scene;
using Aleya.Scene.Components;
using RPG.Core;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;

namespace RPG.FX;

internal class ParticleSystemSettings
{
    public uint RenderMask;
    public int ZOrderOffset;

    [NotNull] public Material? Material = null;
    public Func<Vector2>? OriginGetter;

    public float BoundsWidth;
    public float BoundsHeight;

    public float MinDelay;
    public float MaxDelay;

    public float MinLifetime;
    public float MaxLifetime;

    public float MinScale;
    public float MaxScale;

    public Vector2 Direction;
    public float MinSpeed;
    public float MaxSpeed;

    public Curve? AlphaCurve;

    public int MaxParticles { get; init; }
}

internal class ParticleSystem
{
    private struct Particle
    {
        public readonly float Progress => AliveTime / Duration;

        public float AliveTime;
        public float Duration;
        public float Speed;

        public readonly SpriteComponent Sprite;

        public Particle(SpriteComponent sprite)
        {
            Sprite = sprite;
        }
    }

    public readonly ParticleSystemSettings Settings;

    private readonly Particle[] _particles;
    private readonly SceneNode _root;

    private float _nextSpawnTime;
    private int _numParticles;

    public ParticleSystem(ParticleSystemSettings settings)
    {
        Settings = settings;
        _particles = new Particle[settings.MaxParticles];
        _root = Application.SceneManager.CreateChildSceneNode("ParticleSystem");

        var spriteSettings = new SpriteSettings(settings.Material)
        {
            Usage = GpuUsage.Dynamic,
            RenderMask = settings.RenderMask,
        };

        for (int i = 0; i < settings.MaxParticles; ++i)
        {
            var spr = _root.CreateChildSceneNode("Particle")
                .AttachComponent(new SpriteComponent(spriteSettings)
                {
                    IsEnabled = false,
                });

            _particles[i] = new Particle(spr);
        }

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

    public void SetPosition(float x, float y)
    {
        _root.Transform.SetPosition(x, y);
    }

    public void SetPosition(Vector2 position)
    {
        _root.Transform.SetPosition(position);
    }

    public void Update()
    {
        if (_root.Parent == null)
        {
            return;
        }

        int freeIndex = -1;

        for (int i = 0; i < _particles.Length; ++i)
        {
            var particle = _particles[i];

            if (!particle.Sprite.IsEnabled)
            {
                if (freeIndex < 0)
                {
                    freeIndex = i;
                }

                continue;
            }

            _particles[i].AliveTime += Time.ScaledDeltaTime;
            float progress = particle.Progress;

            if (Settings.AlphaCurve != null)
            {
                _particles[i].Sprite.Color = new Color4f(_particles[i].Sprite.Color, Settings.AlphaCurve.Evaluate(progress));
            }

            if (progress >= 1)
            {
                if (freeIndex < 0)
                {
                    freeIndex = i;
                }

                particle.Sprite.IsEnabled = false;
                --_numParticles;

                continue;
            }

            if (particle.Speed != default
                && Settings.Direction != default)
            {
                particle.Sprite.Transform!.Translate(Settings.Direction * particle.Speed * Time.ScaledDeltaTime);
                particle.Sprite.ZOrder = ZOrdering.Calculate(particle.Sprite.Transform.Translation2D.Y, Settings.ZOrderOffset);
            }
        }

        if (Time.ScaledPlayTime < _nextSpawnTime)
        {
            return;
        }

        RefreshNextSpawnTime();

        if (_numParticles >= Settings.MaxParticles)
        {
            return;
        }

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

        _particles[freeIndex].AliveTime = 0;
        _particles[freeIndex].Duration = Rand.Float(Settings.MinLifetime, Settings.MaxLifetime);
        _particles[freeIndex].Speed = Rand.Float(Settings.MinSpeed, Settings.MaxSpeed);

        var sprite = _particles[freeIndex].Sprite;
        sprite.Transform!.SetPosition(pos);
        sprite.Transform.SetScale(Rand.Float(Settings.MinScale, Settings.MaxScale));
        sprite.ZOrder = ZOrdering.Calculate(sprite.Transform.Translation2D.Y, Settings.ZOrderOffset);
        sprite.IsEnabled = true;

        if (Settings.AlphaCurve != null)
        {
            sprite.Color = new Color4f(sprite.Color, Settings.AlphaCurve.Evaluate(0));
        }

        ++_numParticles;
    }

    private void RefreshNextSpawnTime()
    {
        _nextSpawnTime = Time.ScaledPlayTime + Rand.Float(Settings.MinDelay, Settings.MaxDelay);
    }
}
