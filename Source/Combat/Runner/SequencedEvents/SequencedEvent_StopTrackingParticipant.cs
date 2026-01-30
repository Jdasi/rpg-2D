using RPG.Cameras;

namespace RPG.Combat.Runner.SequencedEvents;

internal class SequencedEvent_StopTrackingParticipant : SequencedEvent
{
    protected override void OnStart()
    {
        GameCamera.ClearTrackingTarget();
        Finish();
    }
}
