
namespace RPG.GlobalEvents;

internal static partial class Events
{
    public static Types.LoadScreenVisibleChanged LoadScreenVisibleChanged;
    public static Types.GameCameraMoved GameCameraMoved;
    public static Types.GamePauseChanged GamePauseChanged;

    public static Types.CinematicStateChanged CinematicStateChanged;

    public static Types.ActorSlotChanged ActorSlotChanged;

    public static Types.CombatEventSequenceStarted CombatEventSequenceStarted;
    public static Types.CombatEventSequenceFinished CombatEventSequenceFinished;
    public static Types.CombatParticipantRegistered CombatParticipantRegistered;
    public static Types.CombatPhaseStarted CombatPhaseStarted;
    public static Types.CombatScenarioFinished CombatScenarioFinished;

    public static Types.PartyFrameActorHoverChanged PartyFrameActorHoverChanged;
    public static Types.PartyFrameActorSelected PartyFrameActorSelected;
}
