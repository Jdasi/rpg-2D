using RPG.Core;
using RPG.Core.StateManagement;
using RPG.Dialogue;
using RPG.FX;
using RPG.FX.Cinematics;
using RPG.GameState;
using RPG.Party;
using RPG.UI.Menus;

namespace RPG.ApplicationState;

internal class ApplicationState_Game : FsmState,
    FsmStateAspects.IOnEnter, FsmStateAspects.IOnExit, FsmStateAspects.IOnUpdate, FsmStateAspects.IFinishWithEvent
{
    public event FsmStateAspects.FinishHandler? Finished;

    private Fsm _fsm;

    public ApplicationState_Game()
    {
        _fsm = new Fsm();
        _fsm.StateChanged += OnStateChanged;

        _fsm.AddState(GameStates.Idle, () => new GameState_Idle());
        _fsm.AddState(GameStates.Exploration, () => new GameState_Exploration());
        _fsm.AddState(GameStates.Combat, () => new GameState_Combat(),
        [
            new FsmState.TriggerData(GameStateTriggers.GoToExploration, GameStates.Exploration),
            new FsmState.TriggerData(GameStateTriggers.GoToIdle, GameStates.Idle),
        ]);
#if DEBUG
        if (CommandLine.TryGetValue(Args.StartupGameState, out var startStateArg)
            && Enum.TryParse<GameStates>(startStateArg, out var startState))
        {
            _fsm.SetInitialState(startState);
        }
        else
#endif
        {
            _fsm.SetInitialState(GameStates.Combat);
        }

        return;

        void OnStateChanged(byte state)
        {
            if (state == (byte)GameStates.Idle)
            {
                _fsm.StateChanged -= OnStateChanged;
                Finished?.Invoke(ApplicationStateTriggers.GoToMenu);
            }
        }
    }

    public void OnEnter()
    {
        GameSystems.PartyManager = new PartyManager();
        GameSystems.PauseMenu = new PauseMenu(() => Finished?.Invoke(ApplicationStateTriggers.GoToMenu));
        GameSystems.CinematicManager = new CinematicManager();
        GameSystems.HitStop = new HitStop();
        GameSystems.DialogueRunner = new DialogueRunner();
        GameSystems.ParallaxManager = new ParallaxManager();
    }

    public void OnExit()
    {
        _fsm.Cleanup();

        GameSystems.Cleanup();
        AssetManager.Flush(AssetRequestSources.Game);
    }

    public void OnUpdate()
    {
        GameSystems.PauseMenu.Update();

        if (!Time.IsPaused)
        {
            GameSystems.HitStop.Update();
            GameSystems.DialogueRunner.Update();
            GameSystems.CinematicManager.Update();

            _fsm.Update();
        }
    }
}
