using Aleya;
using Aleya.Gfx;
using Aleya.Math;
using RPG.Cameras;
using RPG.Characters;
using RPG.Core;
using RPG.Core.Coroutines;
using RPG.FX;
using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;

namespace RPG.Combat.Scenarios.Scripts;

internal class CombatScenarioScript_Scenario0 : CombatScenarioScript
{
    [NotNull] private AmbientEffectSpawner? _windSwirls = null;
    [NotNull] private ParticleSystem? _windParticles = null;

    private ParallaxHandle _parallaxTree0;
    private ParallaxHandle _parallaxTree1;

    protected override void OnStart()
    {
        _windSwirls = new AmbientEffectSpawner(new AmbientEffectSpawnerSettings
        {
            Configs =
            [
                AssetManager.LoadEffectAnimationConfig("Wind_0", AssetRequestSources.Combat),
                AssetManager.LoadEffectAnimationConfig("Wind_1", AssetRequestSources.Combat),
                AssetManager.LoadEffectAnimationConfig("Wind_2", AssetRequestSources.Combat),
            ],
            OriginGetter = () => GameCamera.GetPosition() + new Vector2(-10, 60),
            BoundsWidth = 500,
            BoundsHeight = 200,
            MinDelay = 0.75f,
            MaxDelay = 4f,
            MaxEffects = 2,
        });

        _windParticles = new ParticleSystem(new ParticleSystemSettings
        {
            RenderMask = GameCamera.MASK,
            ZOrderOffset = ZOrdering.GAME_ENVIRONMENT,
            Material = new Material("Materials/Square"),
            OriginGetter = () => GameCamera.GetPosition() + new Vector2(-40, 30),
            BoundsWidth = 600,
            BoundsHeight = 300,
            Direction = new Vector2(0.5f, -0.25f),
            MinSpeed = 7,
            MaxSpeed = 20,
            MinDelay = 0.25f,
            MaxDelay = 0.3f,
            MinLifetime = 1.5f,
            MaxLifetime = 3,
            MinScale = 0.06f,
            MaxScale = 0.07f,
            AlphaCurve = new Curve(
            [
                new Vector2(0, 0),
                new Vector2(0.25f, 1),
                new Vector2(0.75f, 1),
                new Vector2(1, 0),
            ]),
            MaxParticles = 7,
        });

        _parallaxTree0 = GameSystems.ParallaxManager.Add("Plx_Tree_2", new Vector2(-515, -40), ParallaxModes.Near);
        _parallaxTree1 = GameSystems.ParallaxManager.Add("Plx_Tree_2", new Vector2(525, 10), ParallaxModes.Near);
    }

    protected override void OnCleanup()
    {
        _windSwirls.Cleanup();
        _windParticles.Cleanup();

        GameSystems.ParallaxManager.Remove(ref _parallaxTree0);
        GameSystems.ParallaxManager.Remove(ref _parallaxTree1);
    }

    public override void PhaseUpdate(int turnCount, CombatSide side)
    {
        _windSwirls.Update();
        _windParticles.Update();
    }

    public override void PhaseEnd(int turnCount, CombatSide side)
    {
        if (turnCount < 0 && side == CombatSide.Invalid)
        {
            Application.AudioManager.PlayMusic("Enspiron", 3000, 0.15f);
        }
    }

    protected override CombatScenarioCinematic? GetIntroCinematic() => new IntroCinematic();
    protected override CombatScenarioCinematic? GetOutroCinematic() => new OutroCinematic();

    #region Cinematics

    private class IntroCinematic : CombatScenarioCinematic
    {
        private const int MERC_LIGHT_ID = 2;
        private const int FARMER_ID = 5;

        protected override IEnumerator GetRoutine()
        {
            Area farmerStartArea = new Vector2i(6, 7).ToArea();
            Area farmerTargetArea = new Vector2i(10, 7).ToArea();

            Runner.TryGetParticipant(ActorIds.Ossiric, out var ossiric);
            Runner.TryGetParticipant(ActorIds.Theren, out var theren);
            Runner.TryGetParticipant(FARMER_ID, out var farmer);
            Runner.TryGetAliveHostileParticipants(CombatSide.Player, out var hostiles);

            Log.Assert(ossiric != null, LogChannel.Scenario, "Ossiric was null");
            Log.Assert(theren != null, LogChannel.Scenario, "Theren was null");
            Log.Assert(farmer != null, LogChannel.Scenario, "Farmer was null");
            Log.Assert(hostiles != null, LogChannel.Scenario, "Hostiles was null");

            ossiric.Battler.Sprite.IsEnabled = false;
            theren.Battler.Sprite.IsEnabled = false;

            Application.AudioManager.PlayMusic("Rainfall", 5000, 0.2f);
            yield return Wait.Until(LoadScreen.IsFadedOut);

            yield return FocusDialogue(farmer,
                "Leave us be! We don't know who yer' lookin for!");

            yield return FocusDialogue(hostiles[0],
                "Outta the way, serf!\nWe're conductin' official business here.",
                "Approach only if you know about our bounty. Otherwise, scram!");

            Runner.CreateSequence().DoSkill(hostiles[0], hostiles[0].Character.BasicAttack, farmerStartArea);

            yield return FocusDialogue(farmer,
                "AAAAaaaAAaeeeeiiiieeee!");

            Coroutines.Start(FarmerLeaves(), true);
            IEnumerator FarmerLeaves()
            {
                Runner.CreateSequence().DoMove(farmer, farmerTargetArea);
                yield return Wait.ForSeconds(1.2f);
                yield return Lerp.Color(farmer.Battler.Sprite, Color4f.Transparent, 6);
                Runner.UnregisterParticipant(farmer.Id);
            }

            yield return FocusDialogue(hostiles[1],
                "Stop fooling around, someone's coming.");

            yield return FocusReveal(theren, Directions.Right);
            yield return FocusReveal(ossiric, Directions.Right);

            hostiles[0].Battler.SetFacing(Directions.Down);

            yield return FocusDialogue(theren,
                "Hey! Leave the villagers alone!\nYou're looking for me, right? Well here I am.");

            yield return FocusDialogue(hostiles[0],
                "Well well, our bounty's walked right into our lap!\nAnd who's that with ya?");

            yield return FocusDialogue(ossiric,
                "The wrong man in the right place..");

            yield return FocusDialogue(hostiles[0],
                "Waaait a minute. You're that blue haired knight!\nYeah! The one who deserted his order.");

            yield return FocusDialogue(hostiles[1],
                "Last I heard you were wanted for questioning. Ossiric, wasn't it?\nThere's a good sum on your head.");

            yield return FocusDialogue(hostiles[0],
                "It's our lucky day then.\nLet's take 'm both.");

            yield return FocusDialogue(theren,
                "Take a walk in the Maze, asshole! No one's taking anyone.");

            yield return FocusDialogue(hostiles[1],
                "Give it up kid, this doesn't need to get messy.",
                "And I'd be wary of that companion of yours.\nRumor is he's lost his mind.");

            yield return FocusDialogue(ossiric,
                "Enough, let's get this over with.");
        }

        protected override void CustomSkipLogic()
        {
            if (Runner.TryGetParticipant(ActorIds.Ossiric, out var ossiric))
            {
                ossiric.Battler.Sprite.IsEnabled = true;
                ossiric.Battler.Sprite.Color = Color4f.White;
                ossiric.Battler.StateLockRequests.Clear();
                ossiric.ReCenterBattler();
            }

            if (Runner.TryGetParticipant(ActorIds.Theren, out var theren))
            {
                theren.Battler.Sprite.IsEnabled = true;
                theren.Battler.Sprite.Color = Color4f.White;
                theren.Battler.StateLockRequests.Clear();
                theren.ReCenterBattler();
            }

            if (Runner.TryGetParticipant(MERC_LIGHT_ID, out var mercLight))
            {
                mercLight.Battler.SetFacing(Directions.Down);
            }

            if (Runner.TryGetParticipant(FARMER_ID, out _))
            {
                Runner.UnregisterParticipant(FARMER_ID);
            }
        }
    }

    private class OutroCinematic : CombatScenarioCinematic
    {
        protected override IEnumerator GetRoutine()
        {
            Runner.TryGetParticipant(ActorIds.Ossiric, out var ossiric);
            Runner.TryGetParticipant(ActorIds.Theren, out var theren);

            Log.Assert(ossiric != null, LogChannel.Scenario, "Ossiric was null");
            Log.Assert(theren != null, LogChannel.Scenario, "Theren was null");

            Coroutines.Start(SwitchMusic(), true);
            IEnumerator SwitchMusic()
            {
                Application.AudioManager.FadeOutCurrentAudioStream(3000);
                yield return Wait.ForSeconds(1);
                Application.AudioManager.PlayMusic("Rainfall", 1500, 0.2f);
            }

            theren.Battler.SetFacing(CombatHelpers.CalculateFacing(theren, ossiric));
            yield return FocusDialogue(theren,
                "Looks like that's the last of them.\nFor now at least..",
                "What were they talking about? You deserted your order?");

            ossiric.Battler.SetFacing(CombatHelpers.CalculateFacing(ossiric, theren));
            yield return FocusDialogue(ossiric,
                "A story for another time.",
                "Right now we need stock up on supplies and head out.\nLet's go.");
        }
    }

    #endregion
}
