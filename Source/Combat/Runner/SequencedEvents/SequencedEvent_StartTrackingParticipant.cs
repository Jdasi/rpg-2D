using RPG.Cameras;
using RPG.Combat.Participants;
using System.Diagnostics.CodeAnalysis;

namespace RPG.Combat.Runner.SequencedEvents;

internal class SequencedEvent_StartTrackingParticipant : SequencedEvent
{
    [NotNull] public CombatParticipant? Participant { get; init; } = null;
    public bool WaitForFinish { get; init; }
    public float FinishDistance { get; init; }

    protected override void OnStart()
    {
        GameCamera.SetTrackingTarget(Participant);

        if (!WaitForFinish)
        {
            Finish();
        }
    }

    protected override void OnUpdate()
    {
        float dist = GameCamera.DistanceToTrackingTarget();

        if (dist < FinishDistance)
        {
            Finish();
        }
    }
}
