using RPG.Characters;
using RPG.Combat.Runner;
using RPG.Core;
using RPG.Core.JobManagement;
using RPG.Core.JobManagement.Jobs;
using RPG.GlobalEvents;
using RPG.UI;
using RPG.UI.Elements;
using System.Numerics;

namespace RPG.Combat.UI;

internal class PartyFrame
{
    private const float PORTRAIT_X_START = 85;
    private const float PORTRAIT_Y_START = 285;
    private const float PORTRAIT_Y_SPACING = 146;
    private const float PORTRAIT_BG_SCALE = 1f;
    private const float PORTRAIT_SCALE = 0.34f;

    private const float FRAME_HIDE_TARGET_X = -600;
    private const float FRAME_LERP_SPEED = 10;
    private const float SKILL_ELEMENT_SCALE = 0.85f;

    private readonly CombatRunner _runner;
    private readonly UILayerHandle _uiLayer;

    private List<UIPortrait> _portraits;
    private UIPortrait? _selectedPortrait;

    private bool _shouldHideFrame;
    private JobHandle _jobFrameHide;

    public PartyFrame(CombatRunner runner)
    {
        _runner = runner;
        _uiLayer = UIManager.CreateLayer();
        _portraits = [];

        for (int i = 0; i < GameSystems.PartyManager.Actors.Count; ++i)
        {
            var actor = GameSystems.PartyManager.Actors[i];

            var portrait = _uiLayer.AddElement(new UIPortrait(PORTRAIT_BG_SCALE, true));
            portrait.Init(actor);
            portrait.Transform.SetPosition(PORTRAIT_X_START, PORTRAIT_Y_START + (i * PORTRAIT_Y_SPACING));
            portrait.Transform.SetScale(PORTRAIT_SCALE);
            portrait.Interactive = false;

            _portraits.Add(portrait);
        }

        Events.CombatEventSequenceStarted.PartyFrame = this;
        Events.CombatEventSequenceFinished.PartyFrame = this;
        Events.CombatPhaseStarted.PartyFrame = this;
        Events.CombatScenarioFinished.PartyFrame = this;
    }

    public void Cleanup()
    {
        _uiLayer.Destroy();

        Events.CombatEventSequenceStarted.PartyFrame = null;
        Events.CombatEventSequenceFinished.PartyFrame = null;
        Events.CombatPhaseStarted.PartyFrame = null;
        Events.CombatScenarioFinished.PartyFrame = null;
    }

    public void SetVisible(bool visible)
    {
        if (_shouldHideFrame == !visible)
        {
            return;
        }

        _shouldHideFrame = !visible;
        JobRunner.Cancel(ref _jobFrameHide);
        _jobFrameHide = JobRunner.Add(new PositionLerpJob(_uiLayer.Transform!, new Vector2(_shouldHideFrame ? FRAME_HIDE_TARGET_X : 0, 0), FRAME_LERP_SPEED), JobFlags.Scaled);
    }

    public void HandleSelectedActorChanged(ActorData? actor)
    {
        _selectedPortrait?.SetSelected(false);
        _selectedPortrait = null;

        if (actor == null)
        {
            return;
        }

        for (int i = 0; i < _portraits.Count; ++i)
        {
            if (_portraits[i].Actor != actor)
            {
                continue;
            }

            _portraits[i].SetSelected(true);
            _selectedPortrait = _portraits[i];

            break;
        }
    }

    public void HandleActorHovered(ActorData? actor)
    {
        for (int i = 0; i < _portraits.Count; ++i)
        {
            if (_portraits[i].Actor == actor)
            {
                _portraits[i].SetHovered(true);
            }
            else
            {
                _portraits[i].SetHovered(false);
            }
        }
    }

    public void OnCombatEventSequenceStarted()
    {
        SetPortraitsInteractive(false);
    }

    public void OnCombatEventSequenceFinished()
    {
        SetPortraitsInteractive(_runner.Phase is CombatSide.Player);
    }

    public void OnCombatScenarioFinished()
    {
        Events.CombatEventSequenceFinished.PartyFrame = null;

        _uiLayer.SetActive(false);
    }

    public void OnCombatPhaseChanged(CombatSide phase)
    {
        SetPortraitsInteractive(phase is CombatSide.Player);
    }

    private void SetPortraitsInteractive(bool interactive)
    {
        for (int i = 0; i < _portraits.Count; ++i)
        {
            _portraits[i].Interactive = interactive
                && _portraits[i].Actor!.Stats.Health > 0;
        }
    }
}
