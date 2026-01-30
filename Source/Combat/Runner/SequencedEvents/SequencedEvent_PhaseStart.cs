using Aleya;
using Aleya.Gfx;
using Aleya.Math;
using RPG.Cameras;
using RPG.Core;
using RPG.Core.JobManagement;
using RPG.Core.JobManagement.Jobs;
using RPG.GlobalEvents;
using RPG.UI;
using RPG.UI.Elements;
using System.Numerics;

namespace RPG.Combat.Runner.SequencedEvents;

internal class SequencedEvent_PhaseStart : SequencedEvent
{
    private const float START_POS_Y = 775;
    private const float TEXT_SIZE = 100;

    private const float LEFT_TARGET_OFFSET_X = 10;
    private const float RIGHT_TARGET_OFFSET_X = 5;
    private const float HIDDEN_OFFSET = 2000;

    private const float BG_HEIGHT = 280;
    private const float BG_TARGET_ALPHA = 0.7f;
    private const float BG_FADE_SPEED = 7f;
    private const float MAIN_FADE_SPEED = 14f;

    private const float DURATION_IN_OUT = 0.25f;
    private const float DURATION_SLIDE_HANG = 1.5f;
    private const float DURATION_FADE_HANG = 1.5f;

    public CombatSide Phase { get; init; }

    private Color4f _mainColorPlayer = new Color4f(22, 41, 54, 220);
    private Color4f _mainColorEnemy = new Color4f(54, 22, 22, 220);
    private Color4f _sideColor = new Color4f(75, 75, 75);

    private UILayerHandle? _uiLayer;
    private List<JobHandle>? _jobHandles;
    private int _completedJobCount;

    protected override void OnStart()
    {
        if (Phase is CombatSide.Ally or CombatSide.Environment)
        {
            Finish();
            return;
        }

        GameCamera.UserControlDisableRequests.Add(TrackedRequestSources.CombatRunner_PhaseStart);
        Events.CombatPhaseStarted.Send(CombatSide.Invalid);

        _uiLayer = UIManager.CreateLayer();
        _uiLayer.SetPosition(UICamera.Width * 0.5f, START_POS_Y);
        _jobHandles = [];

        var imgBg = _uiLayer.AddElement(new UINonBlockerImage(Color4f.Transparent, new Vector2(UICamera.Width, BG_HEIGHT)));

        var imgMain = _uiLayer.AddElement(new UINonBlockerImage("Materials/Phase/Pb_Main", GpuUsage.Dynamic));
        imgMain.RelativeZOrder = 1;
        imgMain.Transform.SetPosition(-HIDDEN_OFFSET, 0);
        imgMain.Color = Phase is CombatSide.Player
            ? _mainColorPlayer
            : _mainColorEnemy;

        var lblPhase = _uiLayer.AddElement(new UIText($"{Phase} Phase", TEXT_SIZE, Fonts.Numbers, outlineWidth: 0.4f));
        lblPhase.RelativeZOrder = 2;
        lblPhase.Transform.SetPosition(HIDDEN_OFFSET, 0);

        _jobHandles.Add(CreateSlideSequence(imgMain.Transform, -LEFT_TARGET_OFFSET_X));
        _jobHandles.Add(CreateSlideSequence(lblPhase.Transform, RIGHT_TARGET_OFFSET_X));
        _jobHandles.Add(JobRunner.Add(
        [
            new ColorLerpJob(imgBg, new Color4f(0, 0, 0, BG_TARGET_ALPHA), BG_FADE_SPEED, 0.15f),
            new DelayJob(DURATION_FADE_HANG),
            new ActionJob(() =>
            {
                _jobHandles?.Add(JobRunner.Add(
                [
                    new ColorLerpJob(imgMain, Color4f.Transparent, MAIN_FADE_SPEED),
                    new ColorLerpJob(lblPhase, Color4f.Transparent, MAIN_FADE_SPEED),
                ], completedHandler: OnJobComplete));
            }),
            new ColorLerpJob(imgBg, Color4f.Transparent, BG_FADE_SPEED),
        ], flags: JobFlags.Scaled | JobFlags.Sequential, completedHandler: OnJobComplete));

        return;

        JobHandle CreateSlideSequence(Transform transform, float hangTarget)
        {
            float hiddenOffset = hangTarget > 0 ? -HIDDEN_OFFSET : HIDDEN_OFFSET;
            return JobRunner.Add(
            [
                new PositionShiftJob(transform, new Vector2(hangTarget, 0), DURATION_IN_OUT),
                new PositionShiftJob(transform, new Vector2(-hangTarget, 0), DURATION_SLIDE_HANG),
                new PositionShiftJob(transform, new Vector2(hiddenOffset, 0), DURATION_IN_OUT),
            ], flags: JobFlags.Scaled | JobFlags.Sequential, completedHandler: OnJobComplete);
        }
    }

    protected override void OnUpdate()
    {
        if (_jobHandles == null
            || _completedJobCount == _jobHandles.Count)
        {
            _jobHandles = null;
            Finish();
        }
    }

    protected override void OnFinish(bool terminating)
    {
        if (_jobHandles != null)
        {
            foreach (var handle in _jobHandles)
            {
                JobRunner.Cancel(handle);
            }
        }

        _uiLayer?.Destroy();
        Events.CombatPhaseStarted.Send(Phase);

        if (Phase is CombatSide.Player)
        {
            GameCamera.UserControlDisableRequests.Remove(TrackedRequestSources.CombatRunner_PhaseStart);
        }
    }

    private void OnJobComplete(JobHandle handle)
    {
        ++_completedJobCount;
    }
}
