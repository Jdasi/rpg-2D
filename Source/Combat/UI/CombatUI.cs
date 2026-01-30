using Aleya;
using Aleya.Gfx;
using Aleya.Input;
using Aleya.Math;
using Aleya.Resources;
using Aleya.Scene;
using Aleya.Scene.Components;
using RPG.Audio;
using RPG.Cameras;
using RPG.Characters;
using RPG.Combat.AI;
using RPG.Combat.Participants;
using RPG.Combat.Runner;
using RPG.Combat.VisualMaps;
using RPG.Core;
using RPG.GlobalEvents;
using RPG.Input;
using RPG.Input.PlayerControl;
using RPG.Skills;
using System.Numerics;

namespace RPG.Combat.UI;

internal partial class CombatUI : IPlayerControlHandler
{
    private enum CalculateMouseAreaResults
    {
        Invalid,
        Valid,
        ValidFallback,
    }

    public PlayerControlHandlerIds PlayerControlHandlerId => PlayerControlHandlerIds.CombatUI;

    private readonly Color4f OPTION_COLOR_MOVE = new(0, 0.4, 0.8, 0.6);

    private readonly NavGrid _grid;
    private readonly CombatRunner _runner;
    private readonly Material _mapSystemMaterial;
    private readonly Atlas _mapSystemAtlas;
    private readonly RequestTracker _disableCursorRequests;
    private readonly GridCursor _cursor;
    private readonly GridHighlighter _gridHighlighter;
    private readonly ActionFrame _actionFrame;
    private readonly PartyFrame _partyFrame;
    private readonly TextComponent _confirmText;

    private SkillConfig? CurrentSkill => _actionFrame.SelectedSkill ?? _mouseData.ContextualSkill;

    private CombatParticipant? _selectedParticipant;
    private CombatParticipant? _reselectParticipant;
    private FakeVisualBattler? _fakeBattler;
    private List<Area>? _moveAreaOptions;
    private GridTargetingHelper? _gridTargetingHelper;

    private MouseData _mouseData;
    private bool _battlerCursorsEnabled;
    private bool _battlerHealthBarsEnabled;

    public CombatUI(NavGrid grid, CombatRunner runner)
    {
        _grid = grid;
        _runner = runner;

        _mapSystemMaterial = new Material("Materials/CombatUI/MapBattleTilesetSystem");
        _mapSystemAtlas = new Atlas(_mapSystemMaterial.GetTexture(0)!.Dimensions, VisualMap.TILE_SIZE);
        _disableCursorRequests = new();
        _cursor = Application.SceneManager.AttachChild(new GridCursor(_mapSystemMaterial, _mapSystemAtlas, ZOrdering.GAME_MAP_SYSTEM + 10));
        _gridHighlighter = new GridHighlighter(grid, _mapSystemMaterial, _mapSystemAtlas);
        _actionFrame = new ActionFrame(_runner);
        _partyFrame = new PartyFrame(_runner);
        _confirmText = Application.SceneManager.CreateChildSceneNode("CombatUIConfirmText")
            .AttachComponent(new TextComponent(Fonts.Numbers, "Click to\nConfirm", 36, Color4f.White)
            {
                RenderMask = UICamera.MASK,
                ZOrder = ZOrdering.UI_TOOLTIP,
                IsEnabled = false,
            });

        _disableCursorRequests.Toggled += OnDisableCursorRequestsToggled;
        _disableCursorRequests.Set(TrackedRequestSources.LoadScreen, LoadScreen.IsVisible());
        _disableCursorRequests.Add(TrackedRequestSources.CombatRunner_InvalidPhase);
        _actionFrame.SkillSelectionChanged += OnSkillSelectionChanged;
        _cursor.IsEnabled = false;

        PlayerControl.RegisterHandler(this);

        Events.LoadScreenVisibleChanged.CombatUI = this;
        Events.CombatEventSequenceStarted.CombatUI = this;
        Events.CombatEventSequenceFinished.CombatUI = this;
        Events.CombatParticipantRegistered.CombatUI = this;
        Events.CombatPhaseStarted.CombatUI = this;
        Events.CinematicStateChanged.CombatUI = this;
        Events.PartyFrameActorHoverChanged.CombatUI = this;
        Events.PartyFrameActorSelected.CombatUI = this;
        Events.CombatScenarioFinished.CombatUI = this;
    }

    public void Cleanup()
    {
        _cursor.DetachFromParent();
        _confirmText.Node!.DetachFromParent();
        _gridHighlighter.Cleanup();
        _actionFrame.Cleanup();
        _partyFrame.Cleanup();
        _fakeBattler?.Cleanup();

        PlayerControl.UnregisterHandler(this);

        Events.LoadScreenVisibleChanged.CombatUI = null;
        Events.CombatEventSequenceStarted.CombatUI = null;
        Events.CombatEventSequenceFinished.CombatUI = null;
        Events.CombatParticipantRegistered.CombatUI = null;
        Events.CombatPhaseStarted.CombatUI = null;
        Events.CinematicStateChanged.CombatUI = null;
        Events.PartyFrameActorHoverChanged.CombatUI = null;
        Events.PartyFrameActorSelected.CombatUI = null;
        Events.CombatScenarioFinished.CombatUI = null;
    }

    public void Update()
    {
        HandleCursor();

        if (PlayerControl.HasFocus(this))
        {
            HandleInput();
            _gridTargetingHelper?.Update();
        }

        _actionFrame.Update();
        _fakeBattler?.Update();
    }

    public void LateUpdate()
    {
        _confirmText.IsEnabled = _actionFrame.SelectedSkill != null
             && IsSkillTarget(_mouseData.Area, true);

        if (_confirmText.IsEnabled)
        {
            _confirmText.Node!.Transform.SetPosition(UICamera.GetWorldMousePosition() + new Vector2(0, -70));
        }

        if (_mouseData.IsResetFlagSet(MouseData.ResetFlags.HoverParticipantChanged))
        {
            if (_mouseData.LastHoverParticipant != null
                && CurrentSkill != _runner.SkillFocus
                &&
                (CurrentSkill == null
                || IsSkillTarget(_mouseData.Area)))
            {
                AudioClipManager.Play(UIAudioClips.Blik_6);
                _actionFrame.RefreshPotentialPointSpend(_mouseData.ContextualSkill);
                _partyFrame.HandleActorHovered(_mouseData.LastHoverParticipant?.Character as ActorData);
            }
            else
            {
                _actionFrame.RefreshPotentialPointSpend(null);
                _partyFrame.HandleActorHovered(null);
            }
        }

        _mouseData.ClearResetFlags();
    }

    public void GainedFocus()
    {
        _gridTargetingHelper?.SetHighlightingEnabled(true);
        _disableCursorRequests.Remove(TrackedRequestSources.CombatUI_Focus);
    }

    public void LostFocus()
    {
        if (Time.IsPaused)
        {
            return;
        }

        _fakeBattler?.EnableRequests.Remove(TrackedRequestSources.CombatUI_ValidMove);
        _gridTargetingHelper?.SetHighlightingEnabled(false);
        _disableCursorRequests.Add(TrackedRequestSources.CombatUI_Focus);
    }

    public bool HandlePlayerControl()
    {
        return true;
    }

    private void RefreshCursorColor()
    {
        if (_selectedParticipant != null)
        {
            if (_cursor.Area != null
                && _cursor.Area == _selectedParticipant.Area)
            {
                _cursor.Color = Color4b.White;
            }
            else if (IsMoveOption(_mouseData.Area))
            {
                _cursor.Color = Color4b.White;
            }
            else if (IsSkillTarget(_mouseData.Area, true))
            {
                _cursor.Color = Color4b.White;
            }
            else if (_runner.TryGetAliveParticipant(_mouseData.Coord!.Value, out var participant)
                && participant.Side.IsFriendly(_selectedParticipant.Side)
                && participant != _selectedParticipant)
            {
                _cursor.Color = Color4b.White;
            }
            else
            {
                _cursor.Color = Color4b.Red;
            }
        }
        else
        {
            _cursor.Color = Color4b.White;
        }
    }

    private void SelectParticipant(CombatParticipant? participant)
    {
        if (_selectedParticipant == participant)
        {
            return;
        }

        var prevParticipant = _selectedParticipant;
        _selectedParticipant = participant;
        _actionFrame.HandleSelectedParticipantChanged(participant);
        _partyFrame.HandleSelectedActorChanged(participant?.Character as ActorData);
        _mouseData.SetResetFlag(MouseData.ResetFlags.ParticipantChanged, true);
        _mouseData.ContextualSkill = null;

        _gridHighlighter.Clear();
        _fakeBattler?.Cleanup();
        _fakeBattler = null;
        _moveAreaOptions = null;

        if (prevParticipant != null)
        {
            prevParticipant.SetCursorHighlighted(false);
            prevParticipant.HealthBarEnableRequests.Remove(TrackedRequestSources.CombatUI_ParticipantSelected);
        }

        if (_selectedParticipant == null)
        {
            return;
        }

        _fakeBattler = new FakeVisualBattler(_selectedParticipant, _grid, _mapSystemMaterial, _mapSystemAtlas);
        _fakeBattler.PathLengthRefreshed += length => _actionFrame.RefreshPotentialMovementSpend(length);

        _selectedParticipant.SetCursorHighlighted(true);
        _selectedParticipant.HealthBarEnableRequests.Add(TrackedRequestSources.CombatUI_ParticipantSelected);

        SetParticipantCursorsEnabled(true);
        ShowMoveOptions();
    }

    private void ClearParticipantSelection()
    {
        if (_selectedParticipant == null)
        {
            return;
        }

        SetParticipantCursorsEnabled(false);
        SelectParticipant(null);
    }

    private void ShowMoveOptions()
    {
        if (_selectedParticipant == null)
        {
            return;
        }

        if (_selectedParticipant.Movement > 0)
        {
            _moveAreaOptions = _runner.GenerateMoveOptions(_selectedParticipant);
            _gridHighlighter.Highlight(_moveAreaOptions, OPTION_COLOR_MOVE);
        }
        else
        {
            _runner.RefreshAreasBlocked(_selectedParticipant);
        }
    }

    private bool IsMoveOption(Area? area)
    {
        if (_moveAreaOptions == null
            || area == null)
        {
            return false;
        }

        return _moveAreaOptions.Contains(area.Value);
    }

    private bool IsSkillTarget(Area? area, bool checkUsage = false)
    {
        if (_selectedParticipant == null)
        {
            return false;
        }

        var skill = CurrentSkill;

        if (skill == null)
        {
            return false;
        }

        if (checkUsage
            && !_selectedParticipant.CanUseSkill(skill))
        {
            return false;
        }

        if (checkUsage
            && !skill.IsStationary
            && _fakeBattler!.LastPathLength > _selectedParticipant.Movement)
        {
            return false;
        }

        switch (skill.Scope)
        {
            case SkillScopes.Self:
            {
                return PlayerControl.HasFocus(this);
            }

            case SkillScopes.Creature:
            {
                if (area == null
                    || !_runner.TryGetValidTarget(area.Value.BottomLeft, _selectedParticipant, skill, out _))
                {
                    return false;
                }

                return true;
            }

            case SkillScopes.Area:
            case SkillScopes.Line:
            case SkillScopes.FirstInLine:
            case SkillScopes.AnimeLine:
            case SkillScopes.FrontBack:
            case SkillScopes.Charge:
            {
                return _gridTargetingHelper?.HasValidOption() ?? false;
            }

            case SkillScopes.Summon:
            case SkillScopes.Teleport:
            {
                return _mouseData.LastAreaResult is CalculateMouseAreaResults.Valid;
            }
        }

        return false;
    }

    private void HandleInput()
    {
        if (Application.InputManager.IsKeyboardKeyPressed(Bindings.TOGGLE_HEALTH))
        {
            _battlerHealthBarsEnabled = !_battlerHealthBarsEnabled;
            _runner.ForEachParticipant(participant => participant.HealthBarEnableRequests.Set(TrackedRequestSources.CombatUI_UserEnabledHealthBars, _battlerHealthBarsEnabled));
        }

        if (_runner.Phase is CombatSide.Player)
        {
            HandlePlayerPhaseInputs();
        }

        return;

        void HandlePlayerPhaseInputs()
        {
            if (Application.InputManager.IsMouseButtonPressed(MouseButton.Left))
            {
                OnMouseLeftClicked();
            }

            if (Application.InputManager.IsMouseButtonPressed(MouseButton.Right))
            {
                OnMouseRightClicked();
            }

            if (Application.InputManager.IsKeyboardKeyPressed(Bindings.END_TURN))
            {
                _runner.IncrementPhase();
            }

            if (_selectedParticipant != null)
            {
#if DEBUG
                if (Application.InputManager.IsKeyboardKeyPressed(Key.H))
                {
                    _reselectParticipant = _selectedParticipant;
                    _selectedParticipant.DebugRestore();
                    ClearParticipantSelection();
                    SelectParticipant(_reselectParticipant);
                    _reselectParticipant = null;
                    _mouseData = default;
                }
#endif
            }
        }
    }

    private void HandleCursor()
    {
        if (PlayerControl.HasFocus(this))
        {
            RefreshMouseCoord();
        }

        if (_mouseData.HasChangedEnough()
            && !_disableCursorRequests.Any)
        {
            var prevHoverParticipant = _mouseData.LastHoverParticipant;

            if (_mouseData.IsResetFlagSet(MouseData.ResetFlags.CoordChanged
                | MouseData.ResetFlags.ParticipantChanged
                | MouseData.ResetFlags.CursorEnabled))
            {
                _runner.TryGetAliveParticipant(_mouseData.Coord!.Value, out _mouseData.LastHoverParticipant);

                if (_mouseData.LastHoverParticipant != prevHoverParticipant)
                {
                    if (_selectedParticipant != null
                        && _mouseData.LastHoverParticipant != null)
                    {
                        if (!_selectedParticipant.IsFriendly(_mouseData.LastHoverParticipant))
                        {
                            _mouseData.ContextualSkill = _selectedParticipant.Character.BasicAttack;
                        }
                        else
                        {
                            _mouseData.ContextualSkill = null;
                        }
                    }
                    else
                    {
                        _mouseData.ContextualSkill = null;
                    }

                    _mouseData.SetResetFlag(MouseData.ResetFlags.HoverParticipantChanged, true);
                }
            }

            _mouseData.LastAreaResult = TryCalculateCursorArea(out var area);
            _mouseData.SetResetFlag(MouseData.ResetFlags.AreaChanged, _mouseData.Area != area);
            _mouseData.Area = area;
            _mouseData.LastMousePos = PlayerControl.LastMousePos;

            if (_mouseData.IsResetFlagSet(MouseData.ResetFlags.AreaChanged))
            {
                _fakeBattler?.EnableRequests.Set(TrackedRequestSources.CombatUI_ValidMove, _mouseData.LastAreaResult is CalculateMouseAreaResults.Valid);
            }

            if (_mouseData.IsResetFlagSet(MouseData.ResetFlags.HoverParticipantChanged))
            {
                prevHoverParticipant?.HealthBarEnableRequests.Remove(TrackedRequestSources.CombatUI_ParticipantHovered);

                if ((CurrentSkill == null
                    || IsSkillTarget(_mouseData.Area))
                    &&
                    (CurrentSkill?.Scope is not SkillScopes.Self))
                {
                    _mouseData.LastHoverParticipant?.HealthBarEnableRequests.Add(TrackedRequestSources.CombatUI_ParticipantHovered);
                }
            }
        }

        bool prevEnabled = _cursor.IsEnabled;
        _cursor.IsEnabled = _mouseData.LastAreaResult is not CalculateMouseAreaResults.Invalid;

        if (!_cursor.IsEnabled)
        {
            if (prevEnabled)
            {
                HandleCursorDisabledInUpdate();
            }

            return;
        }

        if (_mouseData.IsResetFlagSet(MouseData.ResetFlags.AreaChanged
            | MouseData.ResetFlags.SkillChanged))
        {
            bool isSkillTarget = IsSkillTarget(_mouseData.Area);

            if (_mouseData.LastAreaResult is CalculateMouseAreaResults.Valid
                && _fakeBattler != null)
            {
                int arrivalDist = isSkillTarget ? CurrentSkill!.Range : 0;
                _fakeBattler.Move(_mouseData.Area!.Value, arrivalDist);
            }
            else
            {
                _fakeBattler?.ClearLastMove();
            }
        }

        if (_mouseData.IsResetFlagSet(MouseData.ResetFlags.AreaChanged
            | MouseData.ResetFlags.ParticipantChanged
            | MouseData.ResetFlags.SkillChanged
            | MouseData.ResetFlags.HoverParticipantChanged))
        {
            _cursor.Move(_mouseData.Area!.Value);
            RefreshCursorColor();
        }

        return;

        void HandleCursorDisabledInUpdate()
        {
            if (CurrentSkill != _runner.SkillDash)
            {
                _actionFrame.RefreshPotentialMovementSpend(0);
            }
        }

        CalculateMouseAreaResults TryCalculateCursorArea(out Area area)
        {
            if (_mouseData.Coord == null)
            {
                area = default;
                return CalculateMouseAreaResults.Invalid;
            }

            int size = 0;
            var currentSkill = CurrentSkill;

            if (currentSkill != null)
            {
                switch (currentSkill.Scope)
                {
                    case SkillScopes.Creature:
                    {
                        if (!_runner.TryGetAliveParticipant(_mouseData.Coord.Value, out var participant))
                        {
                            area = default;
                            return CalculateMouseAreaResults.Invalid;
                        }

                        if ((currentSkill.OnlyTargetDowned && !participant.IsDowned)
                            ||
                            (!currentSkill.CanTargetAlly && participant.IsFriendly(_selectedParticipant))
                            ||
                            (!currentSkill.CanTargetEnemy && !participant.IsFriendly(_selectedParticipant))
                            ||
                            (!currentSkill.CanTargetSelf && participant.Id == _selectedParticipant!.Id))
                        {
                            area = default;
                            return CalculateMouseAreaResults.Invalid;
                        }

                        area = participant.Area;
                        return CalculateMouseAreaResults.Valid;
                    }

                    case SkillScopes.Summon:
                    {
                        // TODO - get summon size
                    } break;

                    case SkillScopes.Teleport:
                    {
                        size = _selectedParticipant!.Character.Size;
                    } break;

                    default:
                    {
                        Log.Assert(!currentSkill.RequiresTargetingHelper || (currentSkill.RequiresTargetingHelper && _gridTargetingHelper != null),
                            LogChannel.CombatUI, $"TryCalculateCursorArea - skill requires targeting helper but it was null");
                        area = default;
                        return CalculateMouseAreaResults.Invalid;
                    }
                }
            }
            else
            {
                if (_runner.TryGetAliveParticipant(_mouseData.Coord.Value, out var participant)
                    && participant != _selectedParticipant)
                {
                    area = participant.Area;
                    return CalculateMouseAreaResults.Valid;
                }

                if (_selectedParticipant != null)
                {
                    size = _selectedParticipant.Character.Size;
                }
            }

            if (size == 0)
            {
                area = _mouseData.Coord.Value.ToArea();
                return _grid.IsCoordWalkable(_mouseData.Coord.Value)
                    ? CalculateMouseAreaResults.Valid
                    : CalculateMouseAreaResults.Invalid;
            }

            area = VisualMap.CoordToWorldArea(_mouseData.Coord.Value, size);

            // try to move back to somewhere walkable
            if (!_grid.IsAreaWalkable(area))
            {
                int halfSize = (int)Math.Round(size * 0.5f);
                int projectDist = Math.Max(1, halfSize);

                for (int i = 0; i < 8; ++i)
                {
                    if (TryProjectArea(ref area, (Directions)(1 << i), projectDist))
                    {
                        return CalculateMouseAreaResults.Valid;
                    }
                }

                area = _mouseData.Coord.Value.ToArea();
                return _grid.IsCoordWalkable(_mouseData.Coord.Value)
                    ? CalculateMouseAreaResults.ValidFallback
                    : CalculateMouseAreaResults.Invalid;
            }

            return CalculateMouseAreaResults.Valid;

            bool TryProjectArea(ref Area area, Directions dir, int dist)
            {
                Area projectedArea = area.Project(dir, dist);

                if (!projectedArea.Contains(_mouseData.Coord.Value))
                {
                    return false;
                }

                if (!_grid.IsAreaWalkable(projectedArea))
                {
                    return false;
                }

                area = projectedArea;
                return true;
            }
        }
    }

    private void SetParticipantCursorsEnabled(bool enabled)
    {
        _battlerCursorsEnabled = enabled;
        _runner.ForEachParticipant(participant => participant.Cursor!.IsEnabled = enabled && participant.IsAlive);
    }

    private void RefreshMouseCoord()
    {
        Vector2i coord = VisualMap.WorldToCoord(PlayerControl.LastMousePos);
        _mouseData.SetResetFlag(MouseData.ResetFlags.CoordChanged, _mouseData.Coord != coord);
        _mouseData.Coord = coord;
    }

    private void OnDisableCursorRequestsToggled()
    {
        if (_disableCursorRequests.Any)
        {
            _mouseData.LastHoverParticipant?.HealthBarEnableRequests.Remove(TrackedRequestSources.CombatUI_ParticipantHovered);
            _mouseData = default;
        }
        else
        {
            _mouseData.SetResetFlag(MouseData.ResetFlags.CursorEnabled, true);
        }
    }

    private void OnMouseLeftClicked()
    {
        if (_mouseData.Coord == null
            || _runner.IsRunningSequence)
        {
            return;
        }

        bool isSkillTarget = IsSkillTarget(_mouseData.Area, true);

        if (_actionFrame.SelectedSkill != null)
        {
            if (isSkillTarget)
            {
                PerformSkill();
            }

            return;
        }

        if (isSkillTarget)
        {
            PerformSkill();
        }
        else if (IsMoveOption(_mouseData.Area))
        {
            AudioClipManager.Play(UIAudioClips.Blik_10);
            _reselectParticipant = _selectedParticipant;

            _runner.CreateSequence()
                .StartTrackingParticipant(_selectedParticipant!, finishDistance: 40)
                .DoMove(_selectedParticipant!, _mouseData.Area!.Value)
                .StopTrackingParticipant();

            ClearParticipantSelection();
        }
        else if (_runner.TryGetAliveParticipant(_mouseData.Coord!.Value, out var participant)
            && participant.Side == CombatSide.Player)
        {
            AudioClipManager.Play(UIAudioClips.Blik_9);
            SelectParticipant(participant);
        }

        return;

        void PerformSkill()
        {
            AudioClipManager.Play(UIAudioClips.Blik_10);
            _reselectParticipant = _selectedParticipant;

            var sequence = _runner.CreateSequence()
                .StartTrackingParticipant(_selectedParticipant!, finishDistance: 40);

            if (CurrentSkill!.RequiresTargetingHelper)
            {
                var result = _gridTargetingHelper!.GetResult();

                sequence
                    .MoveInRange(_selectedParticipant!, CurrentSkill, result)
                    .DoSkill(_selectedParticipant!, CurrentSkill, result, _actionFrame.IsCurrentSkillBoosted);
            }
            else
            {
                var area = _mouseData.Area.GetValueOrDefault();

                sequence
                    .MoveInRange(_selectedParticipant!, CurrentSkill, area)
                    .DoSkill(_selectedParticipant!, CurrentSkill, area, _actionFrame.IsCurrentSkillBoosted);
            }

            sequence.StopTrackingParticipant();

            ClearParticipantSelection();
        }
    }

    private void OnMouseRightClicked()
    {
        if (_actionFrame.IsSkillSelected)
        {
            AudioClipManager.Play(UIAudioClips.Blik_16);
            _actionFrame.ClearSkillSelection();
        }
        else if (_selectedParticipant != null)
        {
            AudioClipManager.Play(UIAudioClips.Blik_16);
            ClearParticipantSelection();
            _mouseData = default;
        }
    }

    private void OnSkillSelectionChanged(SkillConfig? skill)
    {
        _mouseData.LastHoverParticipant?.HealthBarEnableRequests.Remove(TrackedRequestSources.CombatUI_ParticipantHovered);
        _mouseData = default;
        _disableCursorRequests.Set(TrackedRequestSources.CombatUI_StationarySkill, skill?.IsStationary ?? false);
        _gridHighlighter.Clear();
        _gridTargetingHelper?.Cleanup();
        _gridTargetingHelper = null;

        if (_selectedParticipant == null
            || skill == null)
        {
            ShowMoveOptions();

            return;
        }

        if (skill.RequiresTargetingHelper)
        {
            _gridTargetingHelper = new(skill, _runner, _selectedParticipant, _grid, _gridHighlighter, _fakeBattler!);
            _gridTargetingHelper.SetHighlightingEnabled(PlayerControl.HasFocus(this));
        }
    }

    public void OnCombatEventSequenceStarted()
    {
        PlayerControl.UnregisterHandler(this);

        _disableCursorRequests.Add(TrackedRequestSources.CombatUI_Sequence);
    }

    public void OnCombatEventSequenceFinished()
    {
        PlayerControl.RegisterHandler(this);

        if (_reselectParticipant != null)
        {
            SelectParticipant(_reselectParticipant);
            _reselectParticipant = null;
        }

        _disableCursorRequests.Remove(TrackedRequestSources.CombatUI_Sequence);
    }

    public void OnCombatScenarioFinished()
    {
        Events.CombatEventSequenceFinished.CombatUI = null;
        Events.CinematicStateChanged.CombatUI = null;

        _disableCursorRequests.Add(TrackedRequestSources.CombatRunner_Scenario);
        _reselectParticipant = null;
    }

    public void OnCombatParticipantRegistered(CombatParticipant participant)
    {
        var cursor = Application.SceneManager.AttachChild(new GridCursor(_mapSystemMaterial, _mapSystemAtlas, ZOrdering.GAME_MAP_SYSTEM + 5));
        cursor.Move(participant.Area);
        cursor.IsEnabled = _battlerCursorsEnabled;

        participant.Cursor = participant.AttachChild(cursor, TransformReattachMode.KeepWorld);
        participant.SetCursorHighlighted(false);
        participant.HealthBarEnableRequests.Set(TrackedRequestSources.CombatUI_UserEnabledHealthBars, _battlerHealthBarsEnabled);
    }

    public void OnCombatPhaseChanged(CombatSide phase)
    {
        if (phase is CombatSide.Player)
        {
            _disableCursorRequests.Remove(TrackedRequestSources.CombatUI_PhaseChange);
        }
        else
        {
            _disableCursorRequests.Add(TrackedRequestSources.CombatUI_PhaseChange);
            ClearParticipantSelection();
        }

        _mouseData.LastAreaResult = CalculateMouseAreaResults.Invalid;
        _disableCursorRequests.Remove(TrackedRequestSources.CombatRunner_InvalidPhase);
    }

    public void OnPartyFrameActorHoverChanged(ActorIds id, bool hovered)
    {
        if (!_runner.TryGetParticipant(id, out var participant))
        {
            return;
        }

        participant.HealthBarEnableRequests.Set(TrackedRequestSources.CombatUI_PartyFrameHovered, hovered);
    }

    public void OnPartyFrameActorSelected(ActorIds id)
    {
        if (!_runner.TryGetParticipant(id, out var participant))
        {
            return;
        }

        if (_selectedParticipant == participant)
        {
            GameCamera.SetTrackingTarget(participant.Transform.Translation2D, true);
        }

        SelectParticipant(participant);
    }

    public void OnCinematicStateChanged(bool state)
    {
        ClearParticipantSelection();

        bool visible = !state;
        _actionFrame.SetVisible(visible);
        _partyFrame.SetVisible(visible);

        _disableCursorRequests.Set(TrackedRequestSources.Cinematic, state);
    }

    public void OnLoadScreenVisibleChanged(bool visible)
    {
        Log.Line(LogChannel.CombatUI, $"OnLoadScreenVisibleChanged - {visible}");
        _disableCursorRequests.Set(TrackedRequestSources.LoadScreen, visible);
    }
}
