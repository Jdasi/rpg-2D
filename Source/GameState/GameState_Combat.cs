using RPG.Cameras;
using RPG.Characters;
using RPG.Combat.AI;
using RPG.Combat.Runner;
using RPG.Combat.Scenarios;
using RPG.Combat.Scenarios.Scripts;
using RPG.Combat.UI;
using RPG.Core;
using RPG.Core.StateManagement;

namespace RPG.GameState;

internal class GameState_Combat : FsmState,
    FsmStateAspects.IOnEnter, FsmStateAspects.IOnExit, FsmStateAspects.IOnUpdate, FsmStateAspects.IOnLateUpdate, FsmStateAspects.IFinishWithEvent
{
    public event FsmStateAspects.FinishHandler? Finished;

    private readonly CombatScenarioConfig _scenario;
    private readonly NavGrid _grid;
    private readonly CombatRunner _runner;
    private readonly CombatUI _ui;

    public GameState_Combat()
    {
        string scenarioName;
#if DEBUG
        if (!CommandLine.TryGetValue(Args.CombatScenario, out scenarioName!))
#endif
        {
            GameSystems.PartyManager.AddActor(ActorIds.Ossiric);
            GameSystems.PartyManager.AddActor(ActorIds.Theren);
            scenarioName = "Scenario_0";
        }

        _scenario = AssetManager.LoadCombatScenarioConfig(scenarioName, AssetRequestSources.Combat);
        _grid = new NavGrid(_scenario.MapSize);
        _runner = new CombatRunner(_grid, _scenario.VisualMapConfig, GetScenarioScript(_scenario.ScriptName));
        _ui = new CombatUI(_grid, _runner);

        return;

        CombatScenarioScript GetScenarioScript(string? name)
        {
            CombatScenarioScript? script = name switch
            {
                "s0" => new CombatScenarioScript_Scenario0(),
                _ => null,
            };
            Log.Assert(script != null, LogChannel.Game, $"CombatScenarioScript was null");
            return script;
        }
    }

    public void OnEnter()
    {
        _runner.ResultReached += OnResultReached;
        _runner.Start(_scenario);

        return;

        void OnResultReached(CombatRunner.Results result)
        {
            _runner.ResultReached -= OnResultReached;

            LoadScreen.Transition(() =>
            {
                GameStateTriggers trigger = result switch
                {
                    CombatRunner.Results.Retry => GameStateTriggers.GoToCombat,
                    _ => GameStateTriggers.GoToIdle,
                };

                Finished?.Invoke(trigger);
            });
        }
    }

    public void OnExit()
    {
        _runner.Cleanup();
        _ui.Cleanup();

        Time.PauseRequests.Clear();
        GameSystems.PartyManager.RestoreAll();
        GameSystems.CinematicManager.Stop();
        GameCamera.ClearTrackingTarget();
        GameCamera.ClearPanBounds();
        GameCamera.ClearFocusFade();
        AssetManager.Flush(AssetRequestSources.Combat);
    }

    public void OnUpdate()
    {
        _runner.Update();
        _ui.Update();
    }

    public void OnLateUpdate()
    {
        _ui.LateUpdate();
    }
}
