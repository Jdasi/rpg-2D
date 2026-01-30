using Aleya.Gfx;
using Aleya.Scene;
using Aleya.Scene.Components;
using RPG.Animation;
using RPG.Audio;
using RPG.Core;
using RPG.Core.Components;
using RPG.Skills;

namespace RPG.Combat.Participants;

internal class VisualBattler : SceneNode
{
    private enum States
    {
        Invalid = -1,

        Healthy,
        Dead,
    }

    public VisualBattlerConfig Config { get; }
    public RequestTracker StateLockRequests { get; }
    public SceneNode ModelRoot { get; }
    public SpriteComponent Sprite { get; }
    public SpriteAnimatorComponent Animator { get; }
    public bool IsPlayingTempAnimation => _tempAnimation != null;
    public Directions Facing { get; private set; }

    private readonly SceneNode _spriteRoot;
    private readonly NodeShakerComponent _shaker;
    private readonly SpriteFlasherComponent _flasher;

    private BattlerAnimationConfig? _stateAnimation;
    private BattlerAnimationConfig? _tempAnimation;

    private States _state = States.Invalid;
    private Func<bool> _aliveGetter;
    private bool _focused;

    public VisualBattler(VisualBattlerConfig config, Directions facing, Func<bool> aliveGetter)
        : base("VisualBattler")
    {
        Config = config;
        StateLockRequests = new();
        StateLockRequests.Toggled += OnStateLockRequestsToggled;

        ModelRoot = CreateChildSceneNode("VisualBattler_Model");
        ModelRoot.Transform.Translate(Config.SpriteFudge);
        _spriteRoot = ModelRoot.CreateChildSceneNode("VisualBattler_Sprite");

        Sprite = _spriteRoot.AttachComponent(new SpriteComponent(new SpriteSettings(Config.Material, config.SpriteSize) { Usage = GpuUsage.Dynamic }));
        Animator = _spriteRoot.AttachComponent(new SpriteAnimatorComponent(Sprite, Config.Atlas));
        _shaker = _spriteRoot.AttachComponent(new NodeShakerComponent(_spriteRoot.Transform.Translation2D));
        _flasher = _spriteRoot.AttachComponent(new SpriteFlasherComponent(Sprite));
        _aliveGetter = aliveGetter;

        Animator.AnimationEventFired += OnAnimationEventFired;

        SetFacing(facing);
        OnStateLockRequestsToggled();
    }

    public void Update()
    {
        if (GameSystems.HitStop.IsActive)
        {
            return;
        }

        Animator.Update();
        _shaker.Update();
        _flasher.Update();
    }

    public void SetFacing(Directions facing, bool keepCurrentFrame = false)
    {
        if (Facing == facing)
        {
            return;
        }

        Facing = facing;
        _spriteRoot.SetFlipped(facing is Directions.Left or Directions.Up);

        if (IsPlayingTempAnimation)
        {
            PlayAnimation(_tempAnimation, keepCurrentFrame);
        }
        else
        {
            PlayAnimation(_stateAnimation, keepCurrentFrame);
        }
    }

    public void PlayTempAnimation(AnimationIds id, bool keepCurrentFrame = false)
    {
        Animator.LastFrameFinished -= OnLastTempAnimationFrameFinished;

        if (!Config.AnimationSet.TryGetAnimationConfig(id, out var animConfig))
        {
            _tempAnimation = null;
            return;
        }

        _tempAnimation = animConfig;
        PlayAnimation(animConfig, keepCurrentFrame);

        if (!StateLockRequests.Any)
        {
            Animator.LastFrameFinished += OnLastTempAnimationFrameFinished;
        }
    }

    public void React(SkillEffectResult result)
    {
        if (result.WasDodged)
        {
            SetFacing(result.SlideDirection.Opposite());
            PlayTempAnimation(AnimationIds.Dodge);
            AudioClipManager.Play("dodge.ogg", 0.4f);

            return;
        }

        if (result.LifeEffectId is not LifeEffectIds.Damage)
        {
            return;
        }

        if (result.WasBlocked)
        {
            SetFacing(result.SourceDirection.Opposite());
        }

        _flasher.FlashWhite(0.05f);
        PlayTempAnimation(result.NewHealth > 0
            ? result.WasBlocked ? AnimationIds.Block : AnimationIds.Flinch
            : AnimationIds.Death);

        if (!result.WasBlocked)
        {
            if (result.WasCrit)
            {
                _shaker.ShakeMedium();
            }
            else
            {
                _shaker.ShakeWeak();
            }
        }

        AudioClipManager.Play(result.NewHealth > 0
            ? result.WasBlocked ? "block.wav" : $"damage_{Rand.Roll(0, 2)}.wav"
            : $"death_{Rand.Roll(0, 0)}.wav"
            , 0.9f);
    }

    public void RefreshZOrder()
    {
        Sprite.ZOrder = ZOrdering.Calculate(this, _aliveGetter() ? ZOrdering.GAME_BATTLER_BASE_ALIVE : ZOrdering.GAME_BATTLER_BASE);

        if (_focused)
        {
            Sprite.ZOrder += ZOrdering.GAME_FOCUS_FADE;
        }
    }

    public void SetFocused(bool focused)
    {
        _focused = focused;
        RefreshZOrder();
    }

    private void SetState(States state)
    {
        if (_state == state
            || StateLockRequests.Any)
        {
            return;
        }

        _state = state;

        Config.AnimationSet.TryGetAnimationConfig(_state switch
        {
            States.Healthy => AnimationIds.Idle,
            States.Dead => AnimationIds.Dead,
            _ => AnimationIds.Invalid,
        }, out _stateAnimation);

        RefreshZOrder();
        PlayAnimation(_stateAnimation);
    }

    private void PlayAnimation(BattlerAnimationConfig? animConfig, bool keepCurrentFrame = true)
    {
        if (animConfig == null)
        {
            return;
        }

        Animator.Play(new SpriteAnimatorComponent.Settings
        {
            AnimationId = animConfig.Id,
            Frames = IteratorInt.Create(Facing switch
            {
                Directions.Down => animConfig.DownFrames,
                Directions.Left => animConfig.DownFrames,
                _ => animConfig.RightFrames,
            }),
            Rate = animConfig.Rate,
            Loop = animConfig.Loop,
            Events = animConfig.Events,
        }, keepCurrentFrame);
    }

    private void OnStateLockRequestsToggled()
    {
        if (StateLockRequests.Any)
        {
            _state = States.Invalid;
        }
        else
        {
            _tempAnimation = null;
            SetState(_aliveGetter() ? States.Healthy : States.Dead);
        }
    }

    private void OnAnimationEventFired(SpriteAnimatorComponent sender, AnimationIds animationId, AnimationEventConfig config)
    {
        switch (config.EventId)
        {
            case AnimationEventIds.Step:
            {
                AudioClipManager.Play($"StepDirt_{Rand.Roll(0, 7)}.ogg", 0.15f);
            } break;

            case AnimationEventIds.Sound:
            {
                AudioClipManager.Play(config.Param1, config.Param2);
            } break;
        }
    }

    private void OnLastTempAnimationFrameFinished(SpriteAnimatorComponent sender, AnimationIds animationId)
    {
        if (_tempAnimation != null
            && animationId != _tempAnimation.Id)
        {
            return;
        }

        _tempAnimation = null;
        Animator.LastFrameFinished -= OnLastTempAnimationFrameFinished;

        SetState(_aliveGetter() ? States.Healthy : States.Dead);
        PlayAnimation(_stateAnimation);
    }
}
