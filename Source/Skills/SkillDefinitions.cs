using Aleya.Gfx;
using RPG.Animation;
using RPG.Combat.Conditions;
using RPG.Core;

namespace RPG.Skills;

internal static class SkillDefinitions
{
    public static SkillConfig Get(SkillIds id, AssetRequestSources source)
    {
        SkillConfig? skill = id switch
        {
            SkillIds.Focus => new SkillConfig(id)
            {
                Name = "Focus",
                Description = "Gain 1 AP.",
                Scope = SkillScopes.Self,
                TPCost = 30,
                Cooldown = 1,
                SelfRegen = new SkillConfig.RegenConfig(ap: 1, tp: 0, movement: 0),
                CanTargetSelf = true,
            },

            SkillIds.Defend => new SkillConfig(id)
            {
                Name = "Defend",
                Description = "Increase block chance by 100%\nuntil the start of your next turn.",
                Scope = SkillScopes.Self,
                APCost = 2,
                Cooldown = 1,
                SelfRegen = new SkillConfig.RegenConfig(ap: 0, tp: 5, movement: 0),
                CanTargetSelf = true,
                ApplyConditionInfo = new ApplyCombatConditionInfo(false,
                [
                    new CombatConditionInfo(CombatConditionIds.Defending, 0),
                ]),
            },

            SkillIds.Dash => new SkillConfig(id)
            {
                Name = "Dash",
                Description = "Gain additional movement equal to\nyour speed until the end of this turn.",
                Scope = SkillScopes.Self,
                APCost = 2,
                Cooldown = 1,
                SelfRegen = new SkillConfig.RegenConfig(ap: 0, tp: 5, movement: 0),
                CanTargetSelf = true,
                ApplyConditionInfo = new ApplyCombatConditionInfo(false,
                [
                    new CombatConditionInfo(CombatConditionIds.Dashing, 0),
                ]),
            },

            SkillIds.Bash => new SkillConfig(id)
            {
                Name = "Bash",
                Description = "Deal 4-5 damage to an enemy.\nand push it back 1 square.",
                Scope = SkillScopes.Creature,
                APCost = 2,
                TPCostBoosted = 20,
                Range = 1,
                ValueMin = 4,
                ValueMax = 5,
                ValuePush = 1,
                SelfRegen = new SkillConfig.RegenConfig(ap: 0, tp: 15, movement: 0),
                CanCrit = true,
                CanTargetEnemy = true,
                IsBlockable = true,
                IsDodgeable = true,
                LifeEffectId = LifeEffectIds.Damage,
                UserAnimationId = AnimationIds.Attack,
                IconMaterial = new Material("Materials/CombatUI/Icons/Shamanskill_01"),
            },

            SkillIds.GuardBreak => new SkillConfig(id)
            {
                Name = "Guard Break",
                Description = "Deal 5-6 damage to an enemy. Can't be\nBlocked. Remove Defending from the\ntarget and inflict Exposed for 3 turns.",
                Scope = SkillScopes.Creature,
                APCost = 2,
                TPCost = 15,
                TPCostBoosted = 40,
                Cooldown = 3,
                Range = 1,
                ValueMin = 5,
                ValueMax = 6,
                CanCrit = true,
                CanTargetEnemy = true,
                IsDodgeable = true,
                LifeEffectId = LifeEffectIds.Damage,
                UserAnimationId = AnimationIds.Attack,
                IconMaterial = new Material("Materials/CombatUI/Icons/Warriorskill_18"),
                RemoveConditionInfo = new RemoveCombatConditionInfo(false,
                [
                    CombatConditionIds.Defending,
                ]),
                ApplyConditionInfo = new ApplyCombatConditionInfo(false,
                [
                    new CombatConditionInfo(CombatConditionIds.Exposed, 3),
                ]),
            },

            SkillIds.HealingSurge => new SkillConfig(id)
            {
                Name = "Healing Surge",
                Description = "Heal yourself or an ally for 6-7\nhit points. Removes Dazed, Burning,\nPoisoned, and Blinded from the target.",
                Scope = SkillScopes.Creature,
                APCost = 1,
                TPCost = 10,
                TPCostBoosted = 30,
                Cooldown = 3,
                Range = 1,
                ValueMin = 6,
                ValueMax = 7,
                CanTargetSelf = true,
                CanTargetAlly = true,
                LifeEffectId = LifeEffectIds.Heal,
                IconMaterial = new Material("Materials/CombatUI/Icons/Warriorskill_11"),
            },

            SkillIds.Rally => new SkillConfig(id)
            {
                Name = "Rally",
                Description = "Restore 1 AP and 10 TP to one ally.\nThe target also gains 2 Movement\nuntil the end of the Phase.",
                Scope = SkillScopes.Creature,
                APCost = 1,
                TPCost = 20,
                Cooldown = 4,
                Range = 4,
                CanTargetAlly = true,
                TargetRegen = new SkillConfig.RegenConfig(ap: 1, tp: 10, movement: 2),
                IconMaterial = new Material("Materials/CombatUI/Icons/Paladinskill_18"),
                ApplyConditionInfo = new ApplyCombatConditionInfo(false,
                [
                    new CombatConditionInfo(CombatConditionIds.Rallied, 0),
                ]),
            },

            SkillIds.MagicBurstArrow => new SkillConfig(id)
            {
                Name = "Magic Burst Arrow",
                Description = "Deal 6-7 damage to all creatures\nin a 2x2 area.",
                Scope = SkillScopes.Area,
                APCost = 2,
                TPCost = 25,
                TPCostBoosted = 45,
                Cooldown = 3,
                Range = 6,
                Radius = 1,
                ValueMin = 6,
                ValueMax = 7,
                CanCrit = true,
                CanTargetSelf = true,
                CanTargetAlly = true,
                CanTargetEnemy = true,
                IsDodgeable = true,
                LifeEffectId = LifeEffectIds.Damage,
                UserAnimationId = AnimationIds.Special1,
                IconMaterial = new Material("Materials/CombatUI/Icons/Archerskill_06"),
            },

            SkillIds.Rebuke => new SkillConfig(id)
            {
                Name = "Rebuke",
                Description = "Deal 6-7 damage to an enemy.\nand push it back 3 squares.",
                Scope = SkillScopes.Creature,
                APCost = 2,
                TPCost = 10,
                TPCostBoosted = 35,
                Cooldown = 2,
                Range = 1,
                ValueMin = 6,
                ValueMax = 7,
                ValuePush = 3,
                CanCrit = true,
                CanTargetEnemy = true,
                IsBlockable = true,
                IsDodgeable = true,
                LifeEffectId = LifeEffectIds.Damage,
                UserAnimationId = AnimationIds.Attack,
                IconMaterial = new Material("Materials/CombatUI/Icons/Assassinskill_35"),
            },

            SkillIds.ShootBow => new SkillConfig(id)
            {
                Name = "Shoot Bow",
                Description = "Deal 4-5 damage to an enemy.",
                Scope = SkillScopes.Creature,
                APCost = 2,
                Range = 6,
                ValueMin = 4,
                ValueMax = 5,
                CanCrit = true,
                CanTargetEnemy = true,
                IsBlockable = true,
                IsDodgeable = true,
                LifeEffectId = LifeEffectIds.Damage,
                UserAnimationId = AnimationIds.Attack,
            },

            SkillIds.TherenBow => new SkillConfig(id)
            {
                Name = "Shoot Bow",
                Description = "Deal 4-5 damage to an enemy.",
                Scope = SkillScopes.Creature,
                APCost = 2,
                TPCostBoosted = 20,
                Cooldown = 1,
                Range = 6,
                ValueMin = 4,
                ValueMax = 5,
                SelfRegen = new SkillConfig.RegenConfig(ap: 0, tp: 5, movement: 0),
                CanCrit = true,
                CanTargetEnemy = true,
                IsBlockable = true,
                IsDodgeable = true,
                LifeEffectId = LifeEffectIds.Damage,
                UserAnimationId = AnimationIds.Special1,
                IconMaterial = new Material("Materials/CombatUI/Icons/Archerskill_27"),
            },

            SkillIds.Slash => new SkillConfig(id)
            {
                Name = "Slash",
                Scope = SkillScopes.Creature,
                APCost = 2,
                Range = 1,
                ValueMin = 4,
                ValueMax = 5,
                CanCrit = true,
                CanTargetEnemy = true,
                IsBlockable = true,
                IsDodgeable = true,
                LifeEffectId = LifeEffectIds.Damage,
                UserAnimationId = AnimationIds.Attack,
            },

            SkillIds.Stab => new SkillConfig(id)
            {
                Name = "Stab",
                Description = "Deal 5-6 damage to an enemy.",
                Scope = SkillScopes.Creature,
                APCost = 2,
                TPCostBoosted = 20,
                Range = 1,
                ValueMin = 5,
                ValueMax = 6,
                SelfRegen = new SkillConfig.RegenConfig(ap: 0, tp: 10, movement: 0),
                CanCrit = true,
                CanTargetEnemy = true,
                IsBlockable = true,
                IsDodgeable = true,
                LifeEffectId = LifeEffectIds.Damage,
                UserAnimationId = AnimationIds.Attack,
                IconMaterial = new Material("Materials/CombatUI/Icons/Warriorskill_02"),
            },

            SkillIds.Strike => new SkillConfig(id)
            {
                Name = "Strike",
                Scope = SkillScopes.Creature,
                APCost = 2,
                Range = 1,
                ValueMin = 5,
                ValueMax = 7,
                CanCrit = true,
                CanTargetEnemy = true,
                IsBlockable = true,
                IsDodgeable = true,
                LifeEffectId = LifeEffectIds.Damage,
                UserAnimationId = AnimationIds.Attack,
            },

            _ => null,
        };

        Log.Assert(skill != null, LogChannel.SkillFactory, $"Get - no skill with id: {id}");
        return skill;
    }
}
