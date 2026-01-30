using Aleya.Gfx;
using Aleya.Resources;
using Aleya.Scene;
using Aleya.Scene.Components;
using RPG.Animation;
using RPG.Audio;
using RPG.Core.Components;
using System.Numerics;

namespace RPG.Core.Nodes;

internal class AnimatedSpriteSettings
{
    public SceneNode Parent { get; init; } = Application.SceneManager.Root;
    public EffectAnimationConfig? Animation { get; init; }
    public Vector2 Position { get; init; }
    public int ZOrder { get; init; }
    public bool StartEnabled { get; init; } = true;
    public bool StartFlipped { get; init; }
    public bool AutoCleanup { get; init; }
    public SpriteAnimatorComponent.AnimationEventFiredHandler? EventFiredHandler { get; init; }
}

internal class AnimatedSprite : SceneNode
{
    public bool IsRunning => _animator.IsRunning;
    public bool IsLooping => _animator.IsLooping;

    private readonly SpriteAnimatorComponent _animator;
    private readonly bool _autoCleanup;

    public static AnimatedSprite Instantiate(AnimatedSpriteSettings settings)
    {
        return settings.Parent.AttachChild(new AnimatedSprite(settings));
    }

    private AnimatedSprite(AnimatedSpriteSettings settings)
        : base("AnimatedSprite")
    {
        Log.Assert(settings.Animation != null, LogChannel.AnimatedSprite, $"Ctor - config was null");

        Transform.Translation2D = settings.Position;
        IsEnabled = settings.StartEnabled;
        _autoCleanup = settings.AutoCleanup;

        var spriteRoot = CreateChildSceneNode("AnimatedSprite_Sprite");
        spriteRoot.Transform.Translate(settings.Animation.Fudge);

        if (settings.StartFlipped)
        {
            spriteRoot.SetFlipped(true);
        }

        var atlas = new Atlas(settings.Animation.Dimensions, settings.Animation.SpriteSize);
        var spriteSettings = new SpriteSettings(settings.Animation.Material, settings.Animation.SpriteSize * settings.Animation.Scale, settings.ZOrder)
        {
            AtlasRegion = atlas.At(0),
            Usage = GpuUsage.Dynamic,
        };
        var sprite = spriteRoot.AttachComponent(new SpriteComponent(spriteSettings));

        _animator = spriteRoot.AttachComponent(new SpriteAnimatorComponent(sprite, atlas));
        _animator.AnimationEventFired += OnAnimationEventFired;

        if (settings.EventFiredHandler != null)
        {
            _animator.AnimationEventFired += settings.EventFiredHandler;
        }

        _animator.IsEnabled = settings.StartEnabled;
        _animator.Play(new SpriteAnimatorComponent.Settings
        {
            AnimationId = AnimationIds.Effect,
            Frames = IteratorInt.Create(settings.Animation.StartFrame, settings.Animation.EndFrame),
            Rate = settings.Animation.Rate,
            Events = settings.Animation.Events,
            Loop = settings.Animation.Loop,
        });
    }

    public void Update()
    {
        if (Parent == null)
        {
            return;
        }

        if (_autoCleanup
            && !_animator.IsRunning)
        {
            DetachFromParent();
            return;
        }

        _animator.Update();
    }

    private void OnAnimationEventFired(SpriteAnimatorComponent sender, AnimationIds animationId, AnimationEventConfig config)
    {
        switch (config.EventId)
        {
            case AnimationEventIds.Sound:
            {
                AudioClipManager.Play(config.Param1, config.Param2);
            } break;
        }
    }
}
