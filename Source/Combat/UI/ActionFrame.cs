using Aleya;
using Aleya.Gfx;
using Aleya.Input;
using Aleya.Math;
using Aleya.Resources;
using Aleya.Scene.Components;
using RPG.Audio;
using RPG.Characters;
using RPG.Combat.Participants;
using RPG.Combat.Runner;
using RPG.Core;
using RPG.Core.JobManagement;
using RPG.Core.JobManagement.Jobs;
using RPG.GlobalEvents;
using RPG.Input;
using RPG.Skills;
using RPG.UI;
using RPG.UI.Elements;
using RPG.UI.Nodes;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;

namespace RPG.Combat.UI;

internal class ActionFrame
{
    private static class BaseElementNames
    {
        public const string CORNER_SECTION          = "a";
        public const string SKILLS_SECTION          = "b";
        public const string EMPTY_OVERLAY           = "c";
        public const string MOVE_SQUARE             = "d";
        public const string MENU_SECTION            = "e";
        public const string MENU_BUTTON_OFF         = "f";
        public const string MENU_BUTTON_ON          = "g";
        public const string END_PHASE_SECTION       = "h";
        public const string END_PHASE_BUTTON_OFF    = "i";
        public const string END_PHASE_BUTTON_ON     = "j";
    }

    private class BaseElementCache
    {
        [NotNull] public UIBaseSkillButton? ButtonFocus = null;
        [NotNull] public UIBaseSkillButton? ButtonDefend = null;
        [NotNull] public UIBaseSkillButton? ButtonDash = null;
        [NotNull] public UICharacterSkillButton[]? CharacterSkillButtons = null;

        [NotNull] public UIFillBarComplex? BarHP = null;
        [NotNull] public UIFillBarComplex? BarTP = null;

        [NotNull] public UIPortrait? Portrait = null;
        [NotNull] public UINonBlockerImage? ImgMoveSquare = null;
        [NotNull] public UIText? LabelNoCharacter = null;
        [NotNull] public UIText? LabelName = null;
        [NotNull] public UIText? LabelHP = null;
        [NotNull] public UIText? LabelAP = null;
        [NotNull] public UIText? LabelAPVal = null;
        [NotNull] public UIText? LabelTP = null;
        [NotNull] public UIText? LabelMovement = null;
    }

    public const float BASE_SKILL_ELEMENT_SIZE_XY = 64;
    public const float CHARACTER_SKILL_ELEMENT_SIZE_XY = 128;
    public const float CHARACTER_SKILL_ELEMENT_BOUND_SIZE_X = 95f;
    public const float CHARACTER_SKILL_ELEMENT_BOUND_SIZE_Y = 92f;

    private readonly Color4f BASE_TEXT_DISABLED_COLOR = new Color4f(50, 50, 50, 255);
    private readonly Color4f RESOURCE_TEXT_SPEND_COLOR = new Color4f(200, 50, 25);
    private readonly Color4f RESOURCE_TEXT_GAIN_COLOR = new Color4f(100, 200, 25);

    private const float FRAME_HIDE_TARGET_X = -400;
    private const float FRAME_LERP_SPEED = 10;
    private const float BASE_SKILL_BUTTON_OFFSET_X = -470;
    private const float CHARACTER_SKILLS_OFFSET_X = 30;
    private const float SKILL_BAR_START_X = 825;
    private const float SKILL_BAR_HIDE_TARGET_X = -1005;
    private const float SKILL_BAR_LERP_SPEED = 20;
    private const float SKILL_ELEMENT_SPACING_X = -12;
    private const float SKILL_ELEMENT_SCALE = 0.85f;
    private const int NUM_SKILL_SLOTS = 8;

    public delegate void SkillSelectionChangedHandler(SkillConfig? skill);
    public SkillSelectionChangedHandler? SkillSelectionChanged;

    public bool IsSkillSelected => _selectedSkillButton != null;
    public bool IsCurrentSkillBoosted => _isBoostModeActive;
    public SkillConfig? SelectedSkill => _selectedSkillButton?.Skill;

    private UICharacterSkillButton _btnBasicAttack => _baseElements.CharacterSkillButtons[0];

    private readonly CombatRunner _runner;
    private readonly Material _baseElementsMaterial;
    private readonly Material _skillElementsMaterial;
    private readonly Material _baseSkillElementsMaterial;
    private readonly Atlas _baseElementsAtlas;
    private readonly Atlas _skillElementsAtlas;
    private readonly Atlas _baseSkillElementsAtlas;
    private readonly UILayerHandle _uiLayerCharacter;
    private readonly UILayerHandle _uiLayerMenu;
    private readonly UILayerHandle _uiLayerEndPhase;
    private readonly UILayerHandle _uiLayerSkillBar;
    private readonly BaseElementCache _baseElements;
    private readonly SkillTooltip _skillTooltip;

    private CombatParticipant? _selectedParticipant;
    private UISkillButton? _selectedSkillButton;
    private SkillConfig? _hoveredSkill;
    private SkillConfig? _contextualSkill;
    private SkillConfig? _boostedSkill;

    private bool _isBoostModeActive;
    private bool _shouldHideFrame;
    private bool _shouldHideSkillBar;
    private JobHandle _jobFrameHide;
    private JobHandle _jobBarHide;

    public ActionFrame(CombatRunner runner)
    {
        _runner = runner;
        _baseElementsMaterial = new Material("Materials/CombatUI/BaseElements");
        _skillElementsMaterial = new Material("Materials/CombatUI/SkillElements");
        _baseSkillElementsMaterial = new Material("Materials/CombatUI/BaseSkillElements");
        _baseElementsAtlas = new Atlas();
        _skillElementsAtlas = new Atlas(_skillElementsMaterial.GetTexture(0)!.Dimensions, new Vector2(CHARACTER_SKILL_ELEMENT_SIZE_XY));
        _baseSkillElementsAtlas = new Atlas(_baseSkillElementsMaterial.GetTexture(0)!.Dimensions, new Vector2(BASE_SKILL_ELEMENT_SIZE_XY));
        _uiLayerCharacter = UIManager.CreateLayer(UICreateLayerFlags.StartDisabled);
        _uiLayerSkillBar = UIManager.CreateLayer(customParent: _uiLayerCharacter);
        _uiLayerMenu = UIManager.CreateLayer(customParent: GameSystems.CinematicManager.BarTopNode);
        _uiLayerEndPhase = UIManager.CreateLayer(customParent: _uiLayerMenu, flags: UICreateLayerFlags.StartDisabled);
        _skillTooltip = new SkillTooltip();
        _uiLayerCharacter.SetActive(true);

        var dimensions = _baseElementsMaterial.GetTexture(0)!.Dimensions;
        _baseElementsAtlas.Add(BaseElementNames.CORNER_SECTION, new Vector2i(16, 159), new Vector2i(343, 352), dimensions);
        _baseElementsAtlas.Add(BaseElementNames.SKILLS_SECTION, new Vector2i(5, 837), new Vector2i(1017, 1019), dimensions);
        _baseElementsAtlas.Add(BaseElementNames.EMPTY_OVERLAY, new Vector2i(16, 690), new Vector2i(907, 822), dimensions);
        _baseElementsAtlas.Add(BaseElementNames.MOVE_SQUARE, new Vector2i(266, 395), new Vector2i(343, 451), dimensions);
        _baseElementsAtlas.Add(BaseElementNames.MENU_SECTION, new Vector2i(360, 572), new Vector2i(438, 663), dimensions);
        _baseElementsAtlas.Add(BaseElementNames.MENU_BUTTON_OFF, new Vector2i(384, 512), new Vector2i(432, 568), dimensions);
        _baseElementsAtlas.Add(BaseElementNames.MENU_BUTTON_ON, new Vector2i(384, 454), new Vector2i(432, 510), dimensions);
        _baseElementsAtlas.Add(BaseElementNames.END_PHASE_SECTION, new Vector2i(507, 572), new Vector2i(805, 641), dimensions);
        _baseElementsAtlas.Add(BaseElementNames.END_PHASE_BUTTON_OFF, new Vector2i(539, 515), new Vector2i(788, 556), dimensions);
        _baseElementsAtlas.Add(BaseElementNames.END_PHASE_BUTTON_ON, new Vector2i(539, 456), new Vector2i(788, 497), dimensions);

        InitLayerBase(out _baseElements);
        SetBarVisible(false, true);

        Events.CombatEventSequenceStarted.ActionFrame = this;
        Events.CombatEventSequenceFinished.ActionFrame = this;
        Events.CombatScenarioFinished.ActionFrame = this;
        GameSystems.PauseMenu.DisableRequests.Toggled += OnPauseMenuDisableToggled;
    }

    public void Cleanup()
    {
        _uiLayerCharacter.Destroy();
        _uiLayerMenu.Destroy();
        _uiLayerEndPhase.Destroy();
        _uiLayerSkillBar.Destroy();
        _skillTooltip.Cleanup();

        JobRunner.Cancel(ref _jobBarHide);
        JobRunner.Cancel(ref _jobFrameHide);

        Events.CombatEventSequenceStarted.ActionFrame = null;
        Events.CombatEventSequenceFinished.ActionFrame = null;
        Events.CombatScenarioFinished.ActionFrame = null;
        GameSystems.PauseMenu.DisableRequests.Toggled -= OnPauseMenuDisableToggled;
    }

    public void SetVisible(bool visible)
    {
        if (_shouldHideFrame == !visible)
        {
            return;
        }

        _shouldHideFrame = !visible;
        JobRunner.Cancel(ref _jobFrameHide);
        _jobFrameHide = JobRunner.Add(new PositionLerpJob(_uiLayerCharacter.Transform!, new Vector2(_shouldHideFrame ? FRAME_HIDE_TARGET_X : 0, 0), FRAME_LERP_SPEED), JobFlags.Scaled);

        SetBarVisible(!_shouldHideFrame && _selectedParticipant != null);
    }

    public void Update()
    {
        if (_selectedParticipant != null
            && !_runner.IsRunningSequence)
        {
            HandleShortcuts();
        }

        return;

        void HandleShortcuts()
        {
            CheckShorcut(Key.Number1);
            CheckShorcut(Key.Number2);
            CheckShorcut(Key.Number3);
            CheckShorcut(Key.Number4);
            CheckShorcut(Key.Number5);
            CheckShorcut(Key.Number6);
            CheckShorcut(Key.Number7);
            CheckShorcut(Key.Number8);
            CheckShorcut(Bindings.TOGGLE_BOOST);
        }

        void CheckShorcut(Key key)
        {
            if (!Application.InputManager.IsKeyboardKeyPressed(key))
            {
                return;
            }

            switch (key)
            {
                case Key.Number1: SelectSlot(0); break;
                case Key.Number2: SelectSlot(1); break;
                case Key.Number3: SelectSlot(2); break;
                case Key.Number4: SelectSlot(3); break;
                case Key.Number5: SelectSlot(4); break;
                case Key.Number6: SelectSlot(5); break;
                case Key.Number7: SelectSlot(6); break;
                case Key.Number8: SelectSlot(7); break;
                case Bindings.TOGGLE_BOOST: ToggleBoost(); break;
            }
        }

        void SelectSlot(int slot)
        {
            Log.Assert(slot >= 0 && slot < NUM_SKILL_SLOTS, LogChannel.ActionFrame, $"SelectSlot - slot out of range: {slot}");
            var button = _baseElements.CharacterSkillButtons[slot];
            SelectSkillOrToggleBoost(button);
        }
    }

    public void HandleSelectedParticipantChanged(CombatParticipant? participant)
    {
        _selectedParticipant = participant;

        ClearSkillSelection();
        InitBaseElementState(participant);
        SetBarVisible(participant != null);

        if (participant == null)
        {
            for (int i = 0; i < _baseElements.CharacterSkillButtons.Length; ++i)
            {
                _baseElements.CharacterSkillButtons[i].ClearSkill();
            }

            return;
        }

        List<(SkillConfig, int)> activeSkills = [(participant.Character.BasicAttack, 0)];
        activeSkills.AddRange(participant.Character.Skills.ActiveInfo);

        for (int i = 0; i < _baseElements.CharacterSkillButtons.Length; ++i)
        {
            (SkillConfig skill, int cooldown) = i < activeSkills.Count ? activeSkills[i] : default;

            if (skill != null)
            {
                _baseElements.CharacterSkillButtons[i].SetSkill(skill, cooldown, participant.HasResourcesForSkill(skill));
            }
            else
            {
                _baseElements.CharacterSkillButtons[i].ClearSkill();
            }
        }
    }

    public void ClearSkillSelection()
    {
        SelectSkill(null);
    }

    public void RefreshPotentialPointSpend(SkillConfig? contextualSkill = null)
    {
        // don't keep boosted skill if context is the only thing holding it
        if (contextualSkill == null
            && _contextualSkill == _boostedSkill
            && _contextualSkill != _selectedSkillButton?.Skill)
        {
            _isBoostModeActive = false;
            _boostedSkill = null;
        }

        _contextualSkill = contextualSkill;

        if (_selectedParticipant == null)
        {
            return;
        }

        SkillConfig? potentialSkill = _hoveredSkill ?? SelectedSkill ?? contextualSkill;
        bool canUseSkill = _selectedParticipant.CanUseSkill(potentialSkill);
        (int apSpend, int apGain) = potentialSkill != null
            ? (potentialSkill.APCost, potentialSkill.SelfRegen.AP)
            : default;

        RefreshBasicAttackHighlight(_btnBasicAttack, contextualSkill);

        if (canUseSkill)
        {
            int potentialTP = _selectedParticipant.TP - (potentialSkill == _boostedSkill ? potentialSkill!.TPCostBoosted : potentialSkill!.TPCost - potentialSkill!.SelfRegen.TP);
            _baseElements.BarTP.SetPotentialValue(potentialTP / (float)_selectedParticipant.Character.Stats.MaxTP);
            RefreshPotentialAPChange(apGain - apSpend);

            if (potentialSkill == _runner.SkillDash)
            {
                _baseElements.LabelMovement.Text = $"{_selectedParticipant.Movement + _selectedParticipant.Character.Stats.Speed}";
                _baseElements.LabelMovement.Color = RESOURCE_TEXT_GAIN_COLOR;
            }
            else
            {
                RefreshPotentialMovementSpend(0);
            }
        }
        else
        {
            RefreshPotentialAPChange(0);
            RefreshPotentialMovementSpend(0);
            _baseElements.BarTP.ClearPotentialValue();
        }

        return;

        void RefreshBasicAttackHighlight(UICharacterSkillButton? button, SkillConfig? contextualSkill)
        {
            if (button == null)
            {
                return;
            }

            button.SetHighlightEnabled(SelectedSkill == button.Skill
                || SelectedSkill == null && contextualSkill == button.Skill);

            button.SetHighlightBoosted(button.Skill == _boostedSkill);
        }

        void RefreshPotentialAPChange(int amount)
        {
            int newAP = Math.Clamp(_selectedParticipant.AP + amount, 0, _selectedParticipant.Character.Stats.MaxAP);
            _baseElements.LabelAPVal.Text = newAP.ToString();

            if (newAP > _selectedParticipant.AP)
            {
                _baseElements.LabelAPVal.Color = RESOURCE_TEXT_GAIN_COLOR;
            }
            else if (newAP < _selectedParticipant.AP)
            {
                _baseElements.LabelAPVal.Color = RESOURCE_TEXT_SPEND_COLOR;
            }
            else
            {
                _baseElements.LabelAPVal.Color = Color4f.White;
            }
        }
    }

    public void RefreshPotentialMovementSpend(int length)
    {
        if (_selectedParticipant == null)
        {
            return;
        }

        if (length <= 0)
        {
            _baseElements.LabelMovement.Text = _selectedParticipant.Movement.ToString();
            _baseElements.LabelMovement.Color = Color4f.White;
        }
        else if (_selectedParticipant.Movement != 0)
        {
            _baseElements.LabelMovement.Text = $"{Math.Max(0, _selectedParticipant.Movement - length)}";
            _baseElements.LabelMovement.Color = RESOURCE_TEXT_SPEND_COLOR;
        }
    }

    private void InitLayerBase(out BaseElementCache baseElements)
    {
        var cornerSection = _uiLayerCharacter.AddElement(new UIImage(
            _baseElementsMaterial,
            _baseElementsAtlas.At(BaseElementNames.CORNER_SECTION)));
        cornerSection.RelativeZOrder = 2;
        cornerSection.Transform.SetPosition(164f, 96.5f);

        var menuSection = _uiLayerMenu.AddElement(new UIImage(
            _baseElementsMaterial,
            _baseElementsAtlas.At(BaseElementNames.MENU_SECTION)));
        menuSection.Transform.SetPosition(922, -84);

        var menuButton = _uiLayerMenu.AddElement(new UISpriteButton(
            _baseElementsMaterial,
            _baseElementsAtlas.At(BaseElementNames.MENU_BUTTON_OFF),
            _baseElementsAtlas.At(BaseElementNames.MENU_BUTTON_ON)));
        menuButton.RelativeZOrder = 1;
        menuButton.Transform.SetPosition(menuSection.Transform.Translation2D + new Vector2(8, 10));
        menuButton.PrimaryCommittedAction += GameSystems.PauseMenu.Show;

        var endPhaseSection = _uiLayerEndPhase.AddElement(new UIImage(
            _baseElementsMaterial,
            _baseElementsAtlas.At(BaseElementNames.END_PHASE_SECTION)));
        endPhaseSection.Transform.SetPosition(menuSection.Transform.Translation2D + new Vector2(-175, 9));

        var endPhaseButton = _uiLayerEndPhase.AddElement(new UISpriteButton(
            _baseElementsMaterial,
            _baseElementsAtlas.At(BaseElementNames.END_PHASE_BUTTON_OFF),
            _baseElementsAtlas.At(BaseElementNames.END_PHASE_BUTTON_ON)));
        endPhaseButton.RelativeZOrder = 1;
        endPhaseButton.Transform.SetPosition(endPhaseSection.Transform.Translation2D + new Vector2(5, 0));
        endPhaseButton.PrimaryCommittedAction += _runner.IncrementPhase;
        endPhaseButton.InitText("End Phase", Fonts.Names, 24);

        var skillsSection = _uiLayerSkillBar.AddElement(new UIImage(
            _baseElementsMaterial,
            _baseElementsAtlas.At(BaseElementNames.SKILLS_SECTION)));
        skillsSection.RelativeZOrder = 1;
        skillsSection.Transform.SetPosition(SKILL_BAR_START_X, 89.5f);

        var btnFocus = _uiLayerSkillBar.AddElement(new UIBaseSkillButton(
            _baseSkillElementsMaterial,
            _baseSkillElementsAtlas,
            _runner.SkillFocus));
        btnFocus.RelativeZOrder = 4;
        btnFocus.Transform.SetPosition(skillsSection.Transform.Translation2D + new Vector2(BASE_SKILL_BUTTON_OFFSET_X, 55));
        btnFocus.PrimaryAction += () => SelectSkill(btnFocus);
        btnFocus.HoveredAction += (hovered) =>
        {
            SetHoveredSkill(hovered ? btnFocus : null);
            RefreshPotentialPointSpend();
        };

        var btnDefend = _uiLayerSkillBar.AddElement(new UIBaseSkillButton(
            _baseSkillElementsMaterial,
            _baseSkillElementsAtlas,
            _runner.SkillDefend));
        btnDefend.RelativeZOrder = 4;
        btnDefend.Transform.SetPosition(skillsSection.Transform.Translation2D + new Vector2(BASE_SKILL_BUTTON_OFFSET_X, -3));
        btnDefend.PrimaryAction += () => SelectSkill(btnDefend);
        btnDefend.HoveredAction += (hovered) =>
        {
            SetHoveredSkill(hovered ? btnDefend : null);
            RefreshPotentialPointSpend();
        };

        var btnDash = _uiLayerSkillBar.AddElement(new UIBaseSkillButton(
            _baseSkillElementsMaterial,
            _baseSkillElementsAtlas,
            _runner.SkillDash));
        btnDash.RelativeZOrder = 4;
        btnDash.Transform.SetPosition(skillsSection.Transform.Translation2D + new Vector2(BASE_SKILL_BUTTON_OFFSET_X, -59));
        btnDash.PrimaryAction += () => SelectSkill(btnDash);
        btnDash.HoveredAction += (hovered) =>
        {
            SetHoveredSkill(hovered ? btnDash : null);
            RefreshPotentialPointSpend();
        };

        float barWidth = 910;
        var hpFillBar = _uiLayerSkillBar.AddElement(new UIFillBarComplex(new Vector2(barWidth, 25), 0));
        hpFillBar.RelativeZOrder = 3;
        hpFillBar.Name = "CombatUIActionBar_TpFillBar";
        hpFillBar.Transform.SetPosition(skillsSection.Transform.Translation2D.X + CHARACTER_SKILLS_OFFSET_X, 53f);
        hpFillBar.BackgroundColor = new Color4f(37, 8, 8);
        hpFillBar.ForegroundColor = new Color4f(171, 33, 33);

        var lblHP = _uiLayerSkillBar.AddElement(new UIText("0", 22, Fonts.Numbers));
        lblHP.Transform.SetPosition(hpFillBar.Transform.Translation2D.X, hpFillBar.Transform.Translation2D.Y);
        lblHP.RelativeZOrder = 6;

        var tpFillBar = _uiLayerSkillBar.AddElement(new UIFillBarComplex(new Vector2(barWidth, 25), 0));
        tpFillBar.RelativeZOrder = 3;
        tpFillBar.Name = "CombatUIActionBar_HpFillBar";
        tpFillBar.Transform.SetPosition(skillsSection.Transform.Translation2D.X + CHARACTER_SKILLS_OFFSET_X, 23f);
        tpFillBar.BackgroundColor = new Color4f(0, 0, 0);
        tpFillBar.ForegroundColor = new Color4f(205, 154, 50);
        tpFillBar.PotentialGrowColor = new Color4f(55, 140, 8);
        tpFillBar.PotentialShrinkColor = new Color4f(140, 55, 8);

        var lblTP = _uiLayerSkillBar.AddElement(new UIText("0", 22, Fonts.Numbers));
        lblTP.Transform.SetPosition(tpFillBar.Transform.Translation2D.X, tpFillBar.Transform.Translation2D.Y);
        lblTP.RelativeZOrder = 6;

        var moveSquare = _uiLayerCharacter.AddElement(new UINonBlockerImage(
            _baseElementsMaterial,
            _baseElementsAtlas.At(BaseElementNames.MOVE_SQUARE),
            GpuUsage.Dynamic));
        moveSquare.Transform.SetPosition(cornerSection.Transform.Translation2D + new Vector2(-115, -60));
        moveSquare.RelativeZOrder = 3;

        var lblMovement = _uiLayerCharacter.AddElement(new UIText("-", 50, Fonts.Numbers));
        lblMovement.Transform.SetPosition(moveSquare.Transform.Translation2D + new Vector2(0, 17));
        lblMovement.RelativeZOrder = 4;

        var lblAP = _uiLayerCharacter.AddElement(new UIText("AP", 26, Fonts.Numbers));
        lblAP.Transform.SetPosition(moveSquare.Transform.Translation2D + new Vector2(200, 0));
        lblAP.RelativeZOrder = 3;

        var lblAPVal = _uiLayerCharacter.AddElement(new UIText("-", 54, Fonts.Numbers));
        lblAPVal.Transform.SetPosition(lblAP.Transform.Translation2D + new Vector2(40, 10));
        lblAPVal.RelativeZOrder = 3;

        var portrait = _uiLayerCharacter.AddElement(new UIPortrait());
        portrait.Transform.SetPosition(cornerSection.Transform.Translation2D + new Vector2(-9.5f, 39));
        portrait.Transform.SetScale(0.58f);
        portrait.RelativeZOrder = 3;

        var lblNoCharacter = _uiLayerCharacter.AddElement(new UIText("No\ncharacter\nselected", 18, Fonts.Names));
        lblNoCharacter.Transform.SetPosition(portrait.Transform.Translation2D + new Vector2(0, 5));
        lblNoCharacter.Color = new Color4f(75, 75, 75);
        lblNoCharacter.RelativeZOrder = 5;

        var lblName = _uiLayerCharacter.AddElement(new UIText("-", 36, Fonts.Names, TextAlignment.LeftCentered));
        lblName.Transform.SetPosition(portrait.Transform.Translation2D + new Vector2(75, 85));

        float skillTotalWidth = ((NUM_SKILL_SLOTS - 1) * CHARACTER_SKILL_ELEMENT_SIZE_XY) + ((NUM_SKILL_SLOTS - 1) * SKILL_ELEMENT_SPACING_X);
        float skillStartPosX = SKILL_BAR_START_X + CHARACTER_SKILLS_OFFSET_X - (skillTotalWidth * 0.5f);
        float skillStartPosY = 121.5f;

        var skillButtons = new UICharacterSkillButton[NUM_SKILL_SLOTS];
        for (int i = 0; i < NUM_SKILL_SLOTS; ++i)
        {
            float posX = skillStartPosX + (i * (CHARACTER_SKILL_ELEMENT_SIZE_XY + SKILL_ELEMENT_SPACING_X));
            UICharacterSkillButton btnSkill = CreateSkillButton(_uiLayerSkillBar, posX, skillStartPosY, i);
            skillButtons[i] = btnSkill;
        }

        baseElements = new BaseElementCache
        {
            CharacterSkillButtons = skillButtons,
            ButtonFocus = btnFocus,
            ButtonDefend = btnDefend,
            ButtonDash = btnDash,
            BarHP = hpFillBar,
            BarTP = tpFillBar,
            LabelNoCharacter = lblNoCharacter,
            LabelName = lblName,
            LabelHP = lblHP,
            LabelAP = lblAP,
            LabelAPVal = lblAPVal,
            LabelTP = lblTP,
            LabelMovement = lblMovement,
            Portrait = portrait,
            ImgMoveSquare = moveSquare,
        };

        InitBaseElementState(null);

        return;

        UICharacterSkillButton CreateSkillButton(UILayerHandle layer, float posX, float posY, int slot)
        {
            var button = layer.AddElement(new UICharacterSkillButton(_skillElementsMaterial, _skillElementsAtlas, slot));

            button.Name = $"CombatUIActionBar_SkillButton_{slot}";
            button.Transform.SetPosition(posX, posY);
            button.RelativeZOrder = 4;
            button.Transform.SetScale(SKILL_ELEMENT_SCALE);
            button.PrimaryAction += () => SelectSkillOrToggleBoost(button);
            button.HoveredAction += (hovered) =>
            {
                SetHoveredSkill(hovered ? button : null);
                RefreshPotentialPointSpend();
            };

            return button;
        }
    }

    private void InitBaseElementState(CombatParticipant? participant)
    {
        bool participantValid = participant != null;

        _baseElements.LabelNoCharacter.IsEnabled = !participantValid;
        _baseElements.LabelName.IsEnabled = participantValid;
        _baseElements.LabelHP.IsEnabled = participantValid;
        _baseElements.LabelTP.IsEnabled = participantValid;
        _baseElements.LabelMovement.IsEnabled = participantValid;
        _baseElements.BarHP.IsEnabled = participantValid;
        _baseElements.BarTP.IsEnabled = participantValid;

        _baseElements.Portrait.Init(participant?.Character as ActorData);
        _baseElements.ButtonFocus.Init(participant);
        _baseElements.ButtonDefend.Init(participant);
        _baseElements.ButtonDash.Init(participant);

        _baseElements.LabelAP.Color = participantValid ? Color4f.White : BASE_TEXT_DISABLED_COLOR;
        _baseElements.LabelAPVal.Color = participantValid ? Color4f.White : BASE_TEXT_DISABLED_COLOR;
        _baseElements.LabelMovement.Color = participantValid ? Color4f.White : BASE_TEXT_DISABLED_COLOR;
        _baseElements.ImgMoveSquare.Color = participantValid ? Color4f.White : BASE_TEXT_DISABLED_COLOR;

        if (participant == null)
        {
            _baseElements.Portrait.Cleanup();
            _baseElements.LabelAPVal.Text = "-";

            return;
        }

        _baseElements.LabelName.Text = participant.Character.Name;
        _baseElements.BarHP.Value = participant.Character.Stats.HealthPercent;
        _baseElements.BarTP.Value = participant.TPPercent;
        _baseElements.LabelHP.Text = $"{participant.Character.Stats.Health} / {participant.Character.Stats.MaxHP}";
        _baseElements.LabelAPVal.Text = participant.AP.ToString();
        _baseElements.LabelTP.Text = $"{participant.TP} / {participant.Character.Stats.MaxTP}";
        _baseElements.LabelMovement.Text = participant.Movement.ToString();
    }

    private void SetHoveredSkill(UISkillButton? button)
    {
        _hoveredSkill = button?.Skill;

        if (_hoveredSkill == null)
        {
            _skillTooltip.Hide();
            return;
        }

        Vector2 center = button!.WorldTransform.Translation2D;
        float xPos = center.X;
        float yPos = center.Y + (button is UICharacterSkillButton ? 57 : 32);

        _skillTooltip.Show(_hoveredSkill, new Vector2(xPos, yPos));
    }

    private void SelectSkill(UISkillButton? button)
    {
        if (button != null)
        {
            AudioClipManager.Play(UIAudioClips.Blik_9);

            if (_selectedParticipant != null
                && !_selectedParticipant.CanUseSkill(button.Skill))
            {
                return;
            }
        }

        if (_selectedSkillButton == button)
        {
            return;
        }

        if (_selectedSkillButton is UICharacterSkillButton characterSkillButton)
        {
            characterSkillButton.SetHighlightBoosted(false);
        }

        _isBoostModeActive = false;
        _contextualSkill = null;
        _boostedSkill = null;

        _selectedSkillButton?.SetHighlightEnabled(false);
        _selectedSkillButton = button;
        _selectedSkillButton?.SetHighlightEnabled(true);

        RefreshPotentialPointSpend();
        SkillSelectionChanged?.Invoke(SelectedSkill);
    }

    private void SetBarVisible(bool visible, bool instant = false)
    {
        if (_shouldHideSkillBar == !visible)
        {
            return;
        }

        _shouldHideSkillBar = !visible;
        JobRunner.Cancel(ref _jobBarHide);

        if (instant)
        {
            _uiLayerSkillBar.Transform!.SetPosition(_shouldHideSkillBar ? SKILL_BAR_HIDE_TARGET_X : 0, 0);
        }
        else
        {
            _jobBarHide = JobRunner.Add(new PositionLerpJob(_uiLayerSkillBar.Transform!, new Vector2(_shouldHideSkillBar ? SKILL_BAR_HIDE_TARGET_X : 0, 0), SKILL_BAR_LERP_SPEED), JobFlags.Scaled);
        }
    }

    private void ToggleBoost()
    {
        if (_selectedParticipant == null)
        {
            return;
        }

        var button = _selectedSkillButton as UICharacterSkillButton;

        if ((button == null
            && _contextualSkill == _btnBasicAttack.Skill)
            ||
            _boostedSkill == _btnBasicAttack.Skill)
        {
            button = _btnBasicAttack;
        }

        if (button == null
            || !button.Skill.CanBoost)
        {
            return;
        }

        if (_selectedParticipant.TP < button.Skill.TPCostBoosted
            || _selectedParticipant.AP < button.Skill.APCost)
        {
            return;
        }

        _isBoostModeActive = !_isBoostModeActive;
        _boostedSkill = _isBoostModeActive ? button.Skill : null;
        button.SetHighlightBoosted(_isBoostModeActive);

        AudioClipManager.Play(_isBoostModeActive ? UIAudioClips.Blik_17 : UIAudioClips.Blik_18);
        RefreshPotentialPointSpend(_contextualSkill);
    }

    private void SelectSkillOrToggleBoost(UICharacterSkillButton? button)
    {
        if (_selectedSkillButton != null
            && _selectedSkillButton == button
            && _selectedSkillButton.Skill.CanBoost
            && _selectedParticipant!.TP >= _selectedSkillButton.Skill.TPCostBoosted)
        {
            ToggleBoost();
        }
        else
        {
            SelectSkill(button);
        }
    }

    public void OnCombatEventSequenceStarted()
    {
        _uiLayerEndPhase.SetActive(false);
    }

    public void OnCombatEventSequenceFinished()
    {
        _uiLayerEndPhase.SetActive(_runner.Phase is CombatSide.Player);
    }

    public void OnCombatScenarioFinished()
    {
        Events.CombatEventSequenceFinished.ActionFrame = null;

        _uiLayerCharacter.SetActive(false);
        _uiLayerSkillBar.SetActive(false);
        _uiLayerEndPhase.SetActive(false);
    }

    public void OnPauseMenuDisableToggled()
    {
        _uiLayerMenu.SetActive(!GameSystems.PauseMenu.DisableRequests.Any);
    }
}
