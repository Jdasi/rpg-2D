
namespace RPG.ApplicationState;

internal enum ApplicationStates
{
    Splash,
    Menu,
    Game,

#if DEBUG
    Editor,
    Testbed,
#endif
}

internal enum ApplicationStateTriggers
{
    GoToSplash,
    GoToMenu,
    GoToGame,

#if DEBUG
    GoToEditor,
    GoToTestbed,
#endif
}
