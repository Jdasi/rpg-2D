
namespace RPG.GameState;

internal enum GameStates
{
    Idle,
    Exploration,
    Combat,
}

internal enum GameStateTriggers
{
    GoToExploration,
    GoToCombat,
    GoToIdle,
}

