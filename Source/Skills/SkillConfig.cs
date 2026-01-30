using Aleya.Gfx;
using RPG.Animation;
using RPG.Combat.Conditions;

namespace RPG.Skills;

public class SkillConfig
{
    public readonly struct RegenConfig(int ap, int tp, int movement)
    {
        public readonly int AP = ap;
        public readonly int TP = tp;
        public readonly int Movement = movement;
    }

    public SkillIds Id { get; }
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public Material? IconMaterial { get; init; }
    public byte APCost { get; init; }
    public byte TPCost { get; init; }
    public byte TPCostBoosted { get; init; }
    public byte Cooldown { get; init; }
    public RegenConfig SelfRegen { get; init; }
    public RegenConfig TargetRegen { get; init; }
    public SkillScopes Scope { get; init; }
    public bool CanTargetSelf { get; init; }
    public bool CanTargetAlly { get; init; }
    public bool CanTargetEnemy { get; init; }
    public bool OnlyTargetDowned { get; init; }
    public byte Range { get; init; }
    public byte Radius { get; init; }
    public byte ValueMin { get; init; }
    public byte ValueMax { get; init; }
    public byte ValuePush { get; init; }
    public byte ValueRecoil { get; init; }
    public bool CanCrit { get; init; }
    public bool CanBoost => TPCostBoosted > 0;
    public bool IsBlockable { get; init; }
    public bool IsDodgeable { get; init; }
    public bool IsMagic { get; init; }
    public bool IsStationary => Scope switch
    {
        SkillScopes.Creature => false,
        SkillScopes.Area => false,
        SkillScopes.Summon => false,
        SkillScopes.Teleport => false,
        _ => true,
    };
    public bool RequiresTargetingHelper => Scope switch
    {
        SkillScopes.Creature => false,
        SkillScopes.Summon => false,
        SkillScopes.Teleport => false,
        _ => true,
    };
    public AnimationIds UserAnimationId { get; init; }
    public LifeEffectIds LifeEffectId { get; init; }
    public RemoveCombatConditionInfo? RemoveConditionInfo { get; init; }
    public ApplyCombatConditionInfo? ApplyConditionInfo { get; init; }
    public EffectAnimationConfig? UserEffectAnimation { get; init; }
    public EffectAnimationConfig? TargetEffectAnimation { get; init; }

    public SkillConfig(SkillIds id)
    {
        Id = id;
    }
}
