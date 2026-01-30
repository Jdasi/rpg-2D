using Aleya;
using Aleya.Math;
using Aleya.Scene;
using RPG.ApplicationState;
using RPG.Audio;
using RPG.Cameras;
using RPG.Core;
using RPG.Core.Coroutines;
using RPG.Core.JobManagement;
using RPG.Core.StateManagement;
using RPG.Input.PlayerControl;
using RPG.UI;
using System.Diagnostics.CodeAnalysis;

namespace RPG;

internal class Application : BaseGame
{
    public static class Settings
    {
        public const float RESOLUTION_WIDTH = 1280;
        public const float RESOLUTION_HEIGHT = 720;

        public const int UI_WIDTH = 1920;
        public const int UI_HEIGHT = 1080;
    }

    public static string Version => _instance.GameVersion;
    public static string Company => _instance.CompanyName;
    public static string Name => _instance.GameName;
    public static Vector2i WinDimensions => _instance.Window!.Dimensions;

    [NotNull]
    private static Application? _instance = null;

    // core systems
    private readonly Time _time;
    private readonly Coroutines _coroutines;
    private readonly JobRunner _jobRunner;
    private readonly AudioClipManager _audioClipManager;
    private readonly UICamera _uiCamera;
    private readonly UIManager _uiManager;
    private readonly LoadScreen _loadScreen;
    private readonly Fsm _fsm;

    // game systems
    private readonly PlayerControl _playerControl;
    private readonly GameCamera _gameCamera;

    public Application()
    {
        _instance = this;
        _time = new Time();
        _coroutines = new Coroutines();
        _jobRunner = new JobRunner();
        _audioClipManager = new AudioClipManager();
        _uiCamera = SceneManager.Root.AttachChild(new UICamera(Settings.UI_WIDTH, Settings.UI_HEIGHT));
        _uiManager = new UIManager();
        _loadScreen = new LoadScreen();
        InitFsm(out _fsm);

        _playerControl = new PlayerControl(_uiManager);
        _gameCamera = SceneManager.Root.AttachChild(new GameCamera(Settings.RESOLUTION_WIDTH, Settings.RESOLUTION_HEIGHT, Window!));

        return;

        void InitFsm(out Fsm fsm)
        {
            fsm = new Fsm();
            fsm.AddState(ApplicationStates.Splash, () => new ApplicationState_Splash(),
            [
                new FsmState.TriggerData(ApplicationStateTriggers.GoToMenu, ApplicationStates.Menu),
            ]);

            fsm.AddState(ApplicationStates.Menu, () => new ApplicationState_Menu(),
            [
                new FsmState.TriggerData(ApplicationStateTriggers.GoToGame, ApplicationStates.Game),
            ]);

            fsm.AddState(ApplicationStates.Game, () => new ApplicationState_Game(),
            [
                new FsmState.TriggerData(ApplicationStateTriggers.GoToMenu, ApplicationStates.Menu),
            ]);
    #if DEBUG
            fsm.AddState(ApplicationStates.Editor, () => new ApplicationState_Editor());
            fsm.AddState(ApplicationStates.Testbed, () => new ApplicationState_Testbed());

            if (CommandLine.TryGetValue(Args.StartupApplicationState, out var startStateArg)
                && Enum.TryParse<ApplicationStates>(startStateArg, out var startState))
            {
                fsm.SetInitialState(startState);
            }
            else
    #endif
            {
                fsm.SetInitialState(ApplicationStates.Splash);
            }

            fsm.Lock();
        }
    }

    public static void Quit()
    {
        _instance.Running = false;
    }

    public override void OnUpdate(float deltaTime)
    {
        // early update
        _time.Update(deltaTime);
        _coroutines.Update();
        _jobRunner.Update();
        _uiManager.Update();
        _playerControl.Update();
        _gameCamera.Update();
        _fsm.Update();

        // late update
        _time.LateUpdate();
#if DEBUG
        DebugUpdate();
#endif
    }

#if DEBUG
    private static void DebugUpdate()
    {
        if (InputManager.IsKeyboardKeyPressed(Aleya.Input.Key.Slash))
        {
            int count = 0;
            LogNodesRecursive(SceneManager.Root, ref count);
        }

        return;

        static void LogNodesRecursive(SceneNode node, ref int count)
        {
            Log.Line(LogChannel.Game, $"{count++} - {node.Name}");

            foreach (var child in node.Children)
            {
                LogNodesRecursive(child, ref count);
            }
        }
    }
#endif
}
