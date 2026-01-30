using Aleya;
using RPG.Cameras;
using RPG.Core.JobManagement;
using RPG.Core.JobManagement.Jobs;
using RPG.GlobalEvents;
using RPG.UI;
using RPG.UI.Elements;
using System.Diagnostics.CodeAnalysis;

namespace RPG.Core;

internal enum FadeModes
{
    Normal,
    Fast,
    Instant,
}

internal class LoadScreen
{
    private const float FADE_IN_SPEED = 3f;
    private const float FADE_OUT_DURATION = 1.2f;

    [NotNull]
    private static LoadScreen? _instance = null;

    private readonly UILayerHandle _uiLayer;
    private readonly UIBlocker _uiBlocker;

    private JobHandle _jobLerp;
    private JobHandle _jobTransition;

    public LoadScreen()
    {
        _instance = this;
        _uiLayer = UIManager.CreateLayer(UICreateLayerFlags.StartDisabled | UICreateLayerFlags.KeepOnTop);
        _uiBlocker = _uiLayer.AddElement(new UIBlocker(Color4f.Transparent));
        _uiBlocker.RelativeZOrder = ZOrdering.UI_LOADING_SCREEN;
        _uiBlocker.Transform.SetPosition(UICamera.Center);
    }

    public static void Transition(Action action, FadeModes mode = FadeModes.Normal)
    {
        Log.Assert(_instance._jobTransition == JobRunner.INVALID_HANDLE, LogChannel.LoadScreen, $"Transition - already running");

        FadeIn(mode);
        Application.AudioManager.FadeOutCurrentAudioStream(5000);
        _instance._jobTransition = JobRunner.Add(
        [
            new AssertJob(IsFadedIn),
            new DelayJob(0.25f),
            new ActionJob(action),
            new DelayJob(0.5f),
        ], JobFlags.Sequential, _ =>
        {
            FadeOut(mode);
            _instance._jobTransition = JobRunner.INVALID_HANDLE;
        });
    }

    public static bool IsVisible()
    {
        return _instance._uiLayer.IsActive();
    }

    public static bool IsFadedIn()
    {
        return _instance._uiLayer.IsActive()
            && _instance._jobLerp is JobRunner.INVALID_HANDLE;
    }

    public static bool IsFadedOut()
    {
        return !_instance._uiLayer.IsActive()
            && _instance._jobLerp is JobRunner.INVALID_HANDLE;
    }

    public static void FadeIn(FadeModes mode = FadeModes.Normal)
    {
        _instance.Fade(true, mode);
    }

    public static void FadeOut(FadeModes mode = FadeModes.Normal)
    {
        _instance.Fade(false, mode);
    }

    private void Fade(bool visible, FadeModes mode)
    {
        if (visible && IsFadedIn()
            ||
            !visible && IsFadedOut())
        {
            return;
        }

        JobRunner.Cancel(ref _jobLerp);

        if (visible)
        {
            Events.LoadScreenVisibleChanged.Send(true);
        }

        if (mode == FadeModes.Instant)
        {
            Log.Assert(_jobTransition == JobRunner.INVALID_HANDLE, LogChannel.LoadScreen, $"Show - a transition was running");
            JobRunner.Cancel(ref _jobLerp);
            _uiLayer.SetActive(visible);
            _uiBlocker.Color = visible ? Color4f.Black : Color4f.Transparent;

            return;
        }

        _uiLayer.SetActive(true);
        JobFlags flags = JobFlags.Sequential;
        JobCompletedHandler completedHandler = handle =>
        {
            _jobLerp = JobRunner.INVALID_HANDLE;
            _uiLayer.SetActive(visible);

            if (!visible)
            {
                Events.LoadScreenVisibleChanged.Send(false);
            }
        };

        if (visible)
        {
            _jobLerp = JobRunner.Add(new ColorLerpJob(_uiBlocker, Color4f.Black,
                mode == FadeModes.Normal ? FADE_IN_SPEED : FADE_IN_SPEED * 2),
                flags, completedHandler);
        }
        else
        {
            _jobLerp = JobRunner.Add(new ColorShiftJob(_uiBlocker, Color4f.Transparent,
                mode == FadeModes.Normal ? FADE_OUT_DURATION : FADE_OUT_DURATION * 0.5f),
                flags, completedHandler);
        }
    }
}
