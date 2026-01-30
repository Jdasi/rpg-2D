using Aleya;
using Aleya.Scene;
using RPG.Characters;
using RPG.Combat.Conditions;
using RPG.Combat.UI;
using RPG.Combat.VisualMaps;
using RPG.Core;
using RPG.Skills;
using System.Numerics;

namespace RPG.Combat.Participants;

internal class CombatParticipant : SceneNode
{
    [Flags]
    private enum ResetFlags
    {
        UsedFocus = Bits.Bit0,
        UsedDefend = Bits.Bit1,
        UsedDash = Bits.Bit2,
    }

    public int Id { get; }
    public CharacterData Character { get; }
    public CombatConditionManager ConditionManager { get; }
    public VisualBattler Battler { get; }
    public TextPopupManager PopupManager { get; }
    public RequestTracker HealthBarEnableRequests { get; }
    public GridCursor? Cursor { get; set; }
    public CombatSide Side { get; }
    public bool IsAlive => Character.Stats.Health > 0;
    public bool IsDowned => ConditionManager.HasCondition(CombatConditionIds.Downed);
    public bool IsMoving => _slideTarget != null;
    public bool IsSettled => !IsMoving && !Battler.IsPlayingTempAnimation;
    public bool CanAct => IsAlive && AP > 0;
    public bool CanMove => IsAlive && Movement > 0;
    public float TPPercent => TP / (float)Character.Stats.MaxTP;

    public Area Area { get; set; }
    public bool ActedThisTurn { get; set; }
    public int AP { get; private set; } = 1;
    public int TP { get; private set; }
    public int Movement { get; private set; }

    private readonly UnitFrame _unitFrame;

    private Vector2? _slideTarget;
    private float _slideSpeed;
    private Bitset _resetFlags;

    public CombatParticipant(int id, CharacterData character, VisualBattlerConfig battlerConfig,
        Area area, CombatSide side, Directions facing)
        : base($"CombatParticipant_{character.Name}")
    {
        Id = id;
        Character = character;
        ConditionManager = new(this);
        Battler = AttachChild(new VisualBattler(battlerConfig, facing, () => IsAlive));
        PopupManager = new(Battler.ModelRoot);
        HealthBarEnableRequests = new();
        Area = area;
        Side = side;

        _unitFrame = AttachChild(new UnitFrame(character.Stats.Health, character.Stats.MaxHP, character.Archetype));
        _unitFrame.Transform.Translate(battlerConfig.HealthFudge);
        _unitFrame.IsEnabled = false;

        Transform.OnChanged += OnTransformChanged;
        HealthBarEnableRequests.Toggled += RefreshHealthBarEnabled;
        character.Stats.HealthChanged += OnHealthChanged;
        character.Stats.Damaged += OnDamaged;
    }

    public void Cleanup()
    {
        DetachFromParent();
        PopupManager.Cleanup();
    }

    public void Update()
    {
        PopupManager.Update();
        Battler.Update();
        HandleSlide();
    }

    public bool CanUseSkill(SkillConfig? skill)
    {
        if (skill == null)
        {
            return false;
        }

        if (!HasResourcesForSkill(skill))
        {
            return false;
        }

        if (IsSkillUnavailable(skill))
        {
            return false;
        }

        return true;
    }

    public bool IsSkillUnavailable(SkillConfig? skill)
    {
        if (skill == null)
        {
            return true;
        }

        if (Character.Skills.IsOnCooldown(skill))
        {
            return true;
        }

        if ((_resetFlags.IsFlagSet((int)ResetFlags.UsedFocus)
            && skill.Id is SkillIds.Focus)
            ||
            (_resetFlags.IsFlagSet((int)ResetFlags.UsedDefend)
            && skill.Id is SkillIds.Defend)
            ||
            (_resetFlags.IsFlagSet((int)ResetFlags.UsedDash)
            && skill.Id is SkillIds.Dash))
        {
            return true;
        }

        return false;
    }

    public bool HasResourcesForSkill(SkillConfig? skill)
    {
        if (skill == null)
        {
            return false;
        }

        if (AP < skill.APCost)
        {
            return false;
        }

        if (TP + skill.SelfRegen.TP < skill.TPCost)
        {
            return false;
        }

        return true;
    }

    public void AdjustAP(int amount)
    {
        AP = Math.Clamp(AP + amount, 0, Character.Stats.MaxAP);
    }

    public void AdjustTP(int amount)
    {
        TP = Math.Clamp(TP + amount, 0, Character.Stats.MaxTP);
    }

    public void AdjustMovement(int amount)
    {
        Movement = Math.Max(0, Movement + amount);
    }

    public void PrepareForTurn()
    {
        _resetFlags = default;

        ActedThisTurn = false;
        Movement = Math.Max(1, Character.Stats.Speed); // Never 0 to encourage battlefield development

        AP = Math.Min(AP + Character.Stats.APRegen, Character.Stats.MaxAP);
        TP = Math.Min(TP + Character.Stats.TPRegen + Rand.Roll(10, 14), Character.Stats.MaxTP);
        Character.Skills.AdjustAllCooldowns(-1);
    }

    public void HandleSkillPerformed(SkillConfig skill, bool boosted)
    {
        Log.Line(LogChannel.CombatParticipant, $"HandleSkillPerformed - {skill.Name}");

        if (skill.Id is SkillIds.Focus)
        {
            _resetFlags.SetFlag((int)ResetFlags.UsedFocus, true);
        }
        else if (skill.Id is SkillIds.Defend)
        {
            _resetFlags.SetFlag((int)ResetFlags.UsedDefend, true);
        }
        else if (skill.Id is SkillIds.Dash)
        {
            _resetFlags.SetFlag((int)ResetFlags.UsedDash, true);
        }

        ConditionManager.OnSkillPerformed(skill);
        Character.Skills.TriggerCooldown(skill);

        AdjustAP(skill.SelfRegen.AP);
        AdjustTP(skill.SelfRegen.TP);
        AdjustMovement(skill.SelfRegen.Movement);

        AdjustAP(-skill.APCost);
        AdjustTP(-(boosted ? skill.TPCostBoosted : skill.TPCost));
    }

    public void React(SkillEffectResult result)
    {
        PopupManager.Enqueue(result.ToPopupInfo());
        Battler.React(result);

        if (result.SlideDirection is not Directions.None)
        {
            _slideTarget = VisualMap.AreaToWorld(result.SlideArea);
            _slideSpeed = Battler.Config.AnimationSet.DodgeSpeed;

            Area = result.SlideArea;
        }
    }

    public void SetCursorHighlighted(bool selected)
    {
        if (Cursor == null)
        {
            return;
        }

        if (selected)
        {
            Cursor.Color = new Color4b(255, 255, 50, 200);
        }
        else
        {
            Cursor.Color = Side.IsFriendly(CombatSide.Player)
                ? new Color4b(255, 255, 255, 125)
                : new Color4b(255, 0, 0, 100);
        }
    }

    public void ResetCursor()
    {
        if (Cursor == null)
        {
            return;
        }

        Cursor.IsEnabled = false;
        SetCursorHighlighted(false);
    }

    public void SetFocused(bool focused)
    {
        Battler.SetFocused(focused);
        _unitFrame.SetFocused(focused);
    }

    public void ReCenterBattler()
    {
        Battler.Transform.Translation2D = default;
    }

    private void HandleSlide()
    {
        if (_slideTarget is null)
        {
            return;
        }

        float dist = Transform.Translation2D.Distance(_slideTarget.Value);

        if (dist >= 0.1f)
        {
            Vector2 step = Vector2.Lerp(Transform.Translation2D, _slideTarget.Value, _slideSpeed * Time.ScaledDeltaTime);
            Vector2 diff = Transform.Translation2D - step;

            if (diff.Length() > 1)
            {
                step = Transform.Translation2D - (diff * 0.6f);
            }

            Transform.SetPosition(step);

            return;
        }

        Transform.SetPosition(_slideTarget.Value);
        _slideTarget = null;
    }

    private void OnTransformChanged(object? sender, EventArgs e)
    {
        Battler.RefreshZOrder();
        Cursor?.RefreshZOrder();
        _unitFrame.RefreshZOrder();
    }

    private void OnHealthChanged(int newValue)
    {
        _unitFrame.RefreshHealth(newValue);
        RefreshHealthBarEnabled();

        if (!IsAlive)
        {
            ConditionManager.Clear();
            Battler.RefreshZOrder();
            PopupManager.EnableHighPriorityMode();
        }
    }

    private void OnDamaged(int amount)
    {
        AdjustTP(Rand.Roll(3, 4));
    }

    private void RefreshHealthBarEnabled()
    {
        _unitFrame.IsEnabled = IsAlive && HealthBarEnableRequests.Any;
    }

#if DEBUG
    public void DebugRestore()
    {
        Character.Init();
        AP = Character.Stats.MaxAP;
        TP = Character.Stats.MaxTP;
        Movement = Character.Stats.Speed;
        _resetFlags = default;
    }
#endif
}
