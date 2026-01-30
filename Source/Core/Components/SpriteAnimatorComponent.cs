using Aleya.Resources;
using Aleya.Scene.Components;
using RPG.Animation;
using System.Diagnostics.CodeAnalysis;

namespace RPG.Core.Components;

internal class SpriteAnimatorComponent : Component
{
    public class Settings
    {
        public AnimationIds AnimationId { get; init; }
        [NotNull] public IteratorInt? Frames { get; init; } = null;
        public float Rate { get; init; }
        public bool Loop { get; init; }
        public AnimationEventConfig[]? Events { get; init; }
    }

    public delegate void LastFrameFinishedHandler(SpriteAnimatorComponent sender, AnimationIds animationId);
    public event LastFrameFinishedHandler? LastFrameFinished;

    public delegate void AnimationEventFiredHandler(SpriteAnimatorComponent sender, AnimationIds animationId, AnimationEventConfig config);
    public event AnimationEventFiredHandler? AnimationEventFired;

    public bool IsRunning { get; private set; }
    public bool IsLooping => _settings?.Loop ?? false;

    private readonly SpriteComponent _sprite;
    private readonly Atlas _atlas;

    private Settings? _settings;
    private float _frameTimer;
    private int _rewindCounter;

    public SpriteAnimatorComponent(SpriteComponent sprite, Atlas atlas)
    {
        _sprite = sprite;
        _atlas = atlas;
    }

    public void Play(Settings settings, bool keepCurrentFrame = false)
    {
        Log.Assert(settings != null, LogChannel.SpriteAnimatorComponent, $"Play - settings was null");
        Log.Assert(settings.Frames != null, LogChannel.SpriteAnimatorComponent, $"Play - frames was null");

        AnimationIds prevId = _settings?.AnimationId ?? AnimationIds.Invalid;
        IteratorInt? prevFrames = _settings?.Frames;

        _settings = settings;

        if (IsEnabled)
        {
            if (keepCurrentFrame
                && settings.AnimationId == prevId)
            {
                settings.Frames.Copy(prevFrames);
            }

            RefreshAtlasRegion(keepCurrentFrame);
        }

        IsRunning = true;
    }

    public void Update()
    {
        if (!IsRunning)
        {
            return;
        }

        if (_settings == null
            || _settings.Frames == null)
        {
            IsRunning = false;
            return;
        }

        bool dirty = false;

        if (IsRunning)
        {
            _frameTimer -= Time.ScaledDeltaTime;

            if (_frameTimer <= 0)
            {
                dirty = true;

                if (!_settings.Frames.MoveNext())
                {
                    IsRunning = _settings.Loop;
                    _settings.Frames.Reset();

                    LastFrameFinished?.Invoke(this, _settings.AnimationId);
                }
            }
        }

        if (dirty && IsRunning)
        {
            RefreshAtlasRegion();
        }
    }

    protected override void OnEnabled()
    {
        RefreshAtlasRegion();
    }

    private void RefreshAtlasRegion(bool keepCurrentFrame = false)
    {
        if (_settings == null
            || _settings.Frames == null)
        {
            return;
        }

        int newFrame = _settings.Frames.Current;
        _sprite.AtlasRegion = _atlas.At(newFrame);

        if (!keepCurrentFrame)
        {
            _frameTimer = _settings.Rate;
            TriggerAnimationEvents(newFrame);
        }
    }

    private void TriggerAnimationEvents(int frame)
    {
        if (_settings == null
            || _settings.Events == null)
        {
            return;
        }

        for (int i = 0; i < _settings.Events.Length; ++i)
        {
            for (int j = 0; j < _settings.Events[i].Frames.Length; ++j)
            {
                if (_settings.Events[i].Frames[j] != frame)
                {
                    continue;
                }

                if (HandleInternalEvent(_settings.Events[i]))
                {
                    continue;
                }

                AnimationEventFired?.Invoke(this, _settings.AnimationId, _settings.Events[i]);
                break;
            }

            if (_settings.Events == null)
            {
                Log.Line(LogChannel.SpriteAnimatorComponent, $"TriggerAnimationEvents - events became null while processing");
                return;
            }
        }
    }

    private bool HandleInternalEvent(AnimationEventConfig @event)
    {
        switch (@event.EventId)
        {
            case AnimationEventIds.Hold:
            {
                _frameTimer += @event.Param1!.AsFloat();
            } return true;

            case AnimationEventIds.Rewind:
            {
                int maxRewinds = @event.Param2?.AsInt32() ?? int.MaxValue;

                if (_rewindCounter < maxRewinds)
                {
                    _settings!.Frames.Rewind(@event.Param1!.AsInt32());
                    ++_rewindCounter;
                }
                else
                {
                    _rewindCounter = 0;
                }
            } return true;

            default: return false;
        }
    }
}
