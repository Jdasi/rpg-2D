using Aleya;
using Aleya.Gfx;
using RPG.Cameras;
using RPG.Core;
using RPG.Core.JobManagement;
using RPG.Core.JobManagement.Jobs;
using RPG.UI;
using RPG.UI.Elements;
using System.Numerics;

namespace RPG.Combat.Runner.SequencedEvents;

internal class SequencedEvent_EndScreen : SequencedEvent
{
    private const float START_POS_Y = 635;
    private const float END_POS_Y = 775;
    private const float TEXT_SIZE = 100;

    private const float BG_HEIGHT = 280;
    private const float BG_TARGET_ALPHA = 0.95f;
    private const float SLIDE_UP_DURATION = 4f;

    private readonly bool _victory;

    private UILayerHandle? _uiLayer;
    private List<JobHandle>? _jobHandles;

    public SequencedEvent_EndScreen(bool victory)
    {
        _victory = victory;
    }

    protected override void OnStart()
    {
        GameCamera.UserControlDisableRequests.Add(TrackedRequestSources.SequencedEvent);
        GameSystems.PauseMenu.DisableRequests.Add(TrackedRequestSources.SequencedEvent);

        _uiLayer = UIManager.CreateLayer();
        _uiLayer.SetPosition(UICamera.Width * 0.5f, START_POS_Y);
        _jobHandles = [];

        var imgBg = _uiLayer.AddElement(new UIBlocker(Color4f.Transparent, new Vector2(UICamera.Width, UICamera.Height) * 2));

        var imgMain = _uiLayer.AddElement(new UINonBlockerImage("Materials/Phase/Pb_Main", GpuUsage.Dynamic));
        imgMain.RelativeZOrder = 1;
        imgMain.Color = new Color4f(_victory ? new Color4f(22, 41, 54, 220) : new Color4f(150, 22, 22, 220), 0);

        var lblPhase = _uiLayer.AddElement(new UIText(_victory ? "Victory" : "Defeat", TEXT_SIZE, Fonts.Numbers, outlineWidth: 0.4f));
        lblPhase.RelativeZOrder = 2;
        lblPhase.Color = new Color4f(_victory ? new Color4f(222, 167, 40) : Color4f.White, 0);

        _jobHandles.Add(JobRunner.Add(
        [
            new PositionShiftJob(_uiLayer.Transform!, new Vector2(_uiLayer.GetPosition().X, END_POS_Y), SLIDE_UP_DURATION),
            new ColorShiftJob(imgBg, new Color4f(imgBg.Color, BG_TARGET_ALPHA), SLIDE_UP_DURATION),
            new ColorShiftJob(imgMain, new Color4f(imgMain.Color, 1f), SLIDE_UP_DURATION),
            new ColorShiftJob(lblPhase, new Color4f(lblPhase.Color, 1f), SLIDE_UP_DURATION),
            new DelayJob(7),
        ], flags: JobFlags.Scaled, completedHandler: _ =>
        {
            Runner.SetResult(CombatRunner.Results.Quit);
        }));
    }

    protected override void OnUpdate()
    {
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
        GameSystems.PauseMenu.DisableRequests.Remove(TrackedRequestSources.SequencedEvent);
        GameCamera.UserControlDisableRequests.Remove(TrackedRequestSources.SequencedEvent);
    }
}
