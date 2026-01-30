
namespace RPG.Core;

internal enum TrackedRequestSources
{
    ApplicationState_Splash,
    ApplicationState_Menu,
    CombatRunner_InvalidPhase,
    CombatRunner_PhaseStart,
    CombatRunner_Scenario,
    CombatUI_Focus,
    CombatUI_ValidMove,
    CombatUI_PhaseChange,
    CombatUI_Sequence,
    CombatUI_StationarySkill,
    CombatUI_ParticipantSelected,
    CombatUI_ParticipantHovered,
    CombatUI_PartyFrameHovered,
    CombatUI_UserEnabledHealthBars,
    CombatUI_GridTargetingHelper,
    Job_FocusReveal,
    LoadScreen,
    PauseMenu,
    SequencedEvent,
    Cinematic,
}
