using RPG.Animation;
using RPG.Combat.Participants;
using RPG.Combat.VisualMaps;
using RPG.Core;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;

namespace RPG.Combat.Runner.SequencedEvents;

internal class SequencedEvent_MoveParticipant : SequencedEvent
{
    [NotNull] public CombatParticipant? Participant { get; init; } = null;
    [NotNull] public Area[]? Path { get; init; } = null;

    private int _pathIndex = -1;
    private float _distToNextPos;
    private float _distanceTravelled;
    private Vector2 _targetPos;
    private Vector2 _dir;

    protected override void OnStart()
    {
        DetermineNextWaypoint();

        Participant.Battler.StateLockRequests.Add(TrackedRequestSources.SequencedEvent);
        Participant.Battler.PlayTempAnimation(AnimationIds.Move);
    }

    protected override void OnUpdate()
    {
        float dist = Participant.Battler.Config.AnimationSet.MoveSpeed * Time.ScaledDeltaTime;

        Participant.Transform.Translate(_dir * dist);
        _distanceTravelled += dist;

        DetermineNextWaypoint();
    }

    private void DetermineNextWaypoint()
    {
        if (_distanceTravelled < _distToNextPos)
        {
            return;
        }

        ++_pathIndex;

        if (_pathIndex > 0)
        {
            Participant.AdjustMovement(-1);
            Participant.Area = Path[_pathIndex];
        }

        if (_pathIndex + 1 >= Path.Length)
        {
            Participant.Transform.SetPosition(_targetPos);
            Finish();

            return;
        }

        Vector2 from = Participant.Transform.Translation2D;
        _targetPos = VisualMap.AreaToWorld(Path[_pathIndex + 1]);
        _dir = (_targetPos - from).Normalized();
        _distToNextPos = Vector2.Distance(from, _targetPos);
        _distanceTravelled = 0;

        var facing = Path[_pathIndex].BottomLeft.CalculateFacing(Path[_pathIndex + 1].BottomLeft);
        Participant.Battler.SetFacing(facing, true);
    }

    protected override void OnFinish(bool terminating)
    {
        Participant.Battler.StateLockRequests.Remove(TrackedRequestSources.SequencedEvent);
    }
}
