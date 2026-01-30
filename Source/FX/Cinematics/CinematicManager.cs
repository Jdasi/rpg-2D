using Aleya;
using Aleya.Gfx;
using Aleya.Scene;
using Aleya.Scene.Components;
using RPG.Cameras;
using RPG.Core;
using RPG.Core.JobManagement;
using RPG.Core.JobManagement.Jobs;
using RPG.GlobalEvents;
using RPG.Input;
using RPG.UI.Nodes;
using System.Numerics;

namespace RPG.FX.Cinematics;

internal class CinematicManager
{
    public bool IsPlaying() => _cinematic != null;
    public SceneNode BarTopNode => _barTop.Node!;

    private const float BLACK_BAR_HEIGHT = 80;
    private const float BLACK_BAR_HEIGHT_HALF = BLACK_BAR_HEIGHT / 2;
    private const float BLACK_BAR_LERP_SPEED = 12;
    private const float SKIP_LERP_SPEED = 3;
    private const float SKIP_BAR_HEIGHT = 50;
    private const float SKIP_BAR_WIDTH = 200;
    private const float SKIP_SHOW_THRESHOLD = 0.25f;
    private const float SKIP_CONFIRM_DURATION = 0.75f;
    private const float SKIP_TOTAL_DURATION = SKIP_SHOW_THRESHOLD + SKIP_CONFIRM_DURATION;
    private const float SKIP_DECAY_RATE = 2.5f;

    private readonly SceneNode _root;
    private readonly SpriteComponent _barTop;
    private readonly SpriteComponent _barBottom;
    private readonly Slider _skipBar;

    private readonly float _barTopOff;
    private readonly float _barTopOn;
    private readonly float _barBottomOff;
    private readonly float _barBottomOn;

    private bool _areBarsVisible;
    private bool _isSkipRequested;
    private float _skipTimer;
    private JobHandle _jobLerp;
    private Cinematic? _cinematic;

    public CinematicManager()
    {
        _barTopOff = UICamera.Height + BLACK_BAR_HEIGHT_HALF;
        _barTopOn = UICamera.Height - BLACK_BAR_HEIGHT_HALF;

        _barBottomOff = -BLACK_BAR_HEIGHT_HALF;
        _barBottomOn = BLACK_BAR_HEIGHT_HALF;

        _root = BaseGame.SceneManager.CreateChildSceneNode("CinematicManager");
        _barTop = CreateBar(_barTopOff);
        _barBottom = CreateBar(_barBottomOff);

        _skipBar = _root.AttachChild(new Slider(new Vector2(72, 7)));
        _skipBar.Name = "CinematicManager_SkipBar";
        _skipBar.RenderMask = UICamera.MASK;
        _skipBar.ZOrder = ZOrdering.GAME_CINEMATIC_BARS + 1;
        _skipBar.BackgroundColor = Color4f.Black;
        _skipBar.ForegroundColor = Color4f.White;
        _skipBar.Transform.SetPosition(UICamera.Width - 77, 27);
        _skipBar.Value = 1;
        _skipBar.IsEnabled = false;

        var skipText = _skipBar.CreateChildSceneNode("CinematicManager_SkipBarText")
            .AttachComponent(new TextComponent(
                font: Fonts.Names,
                text: "Skip",
                fontSize: 28,
                color: Color4f.White,
                zOrder: ZOrdering.GAME_CINEMATIC_BARS + 1,
                renderMask: UICamera.MASK));
        skipText.Transform!.SetPosition(0, 20);

        Events.GamePauseChanged.CinematicManager = this;

        return;

        SpriteComponent CreateBar(float yPos)
        {
            var node = _root.CreateChildSceneNode("CinematicBar");
            node.Transform.SetPosition(UICamera.Width * 0.5f, yPos);

            var sprite = node.AttachComponent(new SpriteComponent(new SpriteSettings(
                new Material(BuiltinMaterials.UntexturedSingleColor),
                new Vector2(UICamera.Width, BLACK_BAR_HEIGHT),
                ZOrdering.GAME_CINEMATIC_BARS)
            {
                RenderMask = UICamera.MASK,
                Color = Color4f.Black,
            }));

            return sprite;
        }
    }

    public void Cleanup()
    {
        _root.DetachFromParent();
        Stop();

        JobRunner.Cancel(ref _jobLerp);
        Events.GamePauseChanged.CinematicManager = null;
    }

    public void Play(Cinematic cinematic, bool instantBars = false)
    {
        Log.Assert(_cinematic == null, LogChannel.CinematicManager, "Play - already playing");
        _cinematic = cinematic;

        ResetSkip();
        SetBarsVisible(true, instantBars);

        Events.CinematicStateChanged.Send(true);
        GameCamera.UserControlDisableRequests.Add(TrackedRequestSources.Cinematic);
    }

    public void Stop()
    {
        if (_cinematic == null)
        {
            return;
        }

        _cinematic.Terminate();
        _cinematic = null;

        ResetSkip();
        SetBarsVisible(false);

        Events.CinematicStateChanged.Send(false);
        GameCamera.UserControlDisableRequests.Remove(TrackedRequestSources.Cinematic);
    }

    public void Update()
    {
        if (_cinematic == null)
        {
            return;
        }

        if (!AreBarsVisible())
        {
            return;
        }

        if (HandleSkip())
        {
            _cinematic.HandleSkip();
        }

        if (!_cinematic.Run())
        {
            Stop();
        }

        return;

        bool HandleSkip()
        {
            if (_isSkipRequested
                || LoadScreen.IsVisible())
            {
                return false;
            }

            if (BaseGame.InputManager.IsKeyboardKeyDown(Bindings.SKIP_CINEMATIC))
            {
                _skipTimer += Time.ScaledDeltaTime;

                if (_skipTimer >= SKIP_SHOW_THRESHOLD)
                {
                    _skipBar.IsEnabled = true;
                }
            }
            else if (_skipTimer > 0)
            {
                _skipTimer = Math.Max(0, _skipTimer - Time.ScaledDeltaTime * SKIP_DECAY_RATE);

                if (_skipTimer < SKIP_SHOW_THRESHOLD)
                {
                    _skipBar.IsEnabled = false;
                }
            }

            if (!_skipBar.IsEnabled)
            {
                return false;
            }

            float skipProgress = (_skipTimer - SKIP_SHOW_THRESHOLD) / SKIP_CONFIRM_DURATION;
            _skipBar.Value = skipProgress;

            if (skipProgress >= 1)
            {
                _isSkipRequested = true;
                _skipBar.IsEnabled = false;

                return true;
            }

            return false;
        }
    }

    public bool AreBarsVisible()
    {
        return _areBarsVisible && _jobLerp == default;
    }

    private void SetBarsVisible(bool visible, bool immediate = false)
    {
        float middle = UICamera.Width * 0.5f;

        Vector2 topTarget = new Vector2(middle, visible ? _barTopOn : _barTopOff);
        Vector2 bottomTarget = new Vector2(middle, visible ? _barBottomOn : _barBottomOff);

        JobRunner.Cancel(ref _jobLerp);

        if (immediate)
        {
            _areBarsVisible = visible;
            _barTop.Transform!.Translation2D = topTarget;
            _barBottom.Transform!.Translation2D = bottomTarget;
        }
        else
        {
            _jobLerp = JobRunner.Add(
            [
                new PositionLerpJob(_barTop.Transform!, topTarget, BLACK_BAR_LERP_SPEED),
                new PositionLerpJob(_barBottom.Transform!, bottomTarget, BLACK_BAR_LERP_SPEED)
            ], JobFlags.Scaled, completedHandler: handle =>
            {
                _areBarsVisible = visible;
                _jobLerp = default;
            });
        }
    }

    private void ResetSkip()
    {
        _isSkipRequested = false;
        _skipBar.IsEnabled = false;
        _skipBar.Value = 0;
        _skipTimer = 0;
    }

    public void OnGamePauseChanged(bool value)
    {
        if (!value)
        {
            return;
        }

        ResetSkip();
    }
}
