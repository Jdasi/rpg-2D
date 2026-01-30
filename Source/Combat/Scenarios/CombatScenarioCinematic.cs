using Aleya;
using RPG.Cameras;
using RPG.Combat.Participants;
using RPG.Combat.Runner;
using RPG.Combat.VisualMaps;
using RPG.Core;
using RPG.Core.Coroutines;
using RPG.Dialogue;
using RPG.FX.Cinematics;
using System.Collections;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;

namespace RPG.Combat.Scenarios;

internal abstract class CombatScenarioCinematic : Cinematic
{
    [NotNull]
    protected CombatRunner? Runner { get; private set; } = null;

    [NotNull]
    private ICoroutineHandle? _coroutineHandle { get; set; } = null;

    public void SetDependencies(CombatRunner runner)
    {
        Runner = runner;
    }

    protected sealed override void OnStart()
    {
        _coroutineHandle = Coroutines.Start(Wrap(GetRoutine()));

        return;

        IEnumerator Wrap(IEnumerator root)
        {
            yield return root;

            if (Coroutines.IsCurrentCancelled())
            {
                yield break;
            }

            Finish();
        }
    }

    protected sealed override void OnFinish(bool terminating)
    {
        _coroutineHandle.Cancel(Coroutines.CancelModes.Immediate);
        GameCamera.ClearTrackingTarget();
        GameSystems.DialogueRunner.End();
        CustomFinishLogic(terminating);
    }

    protected sealed override void OnSkip()
    {
        Runner.ResetCamera();
        Runner.ClearSequence();
        Runner.ForEachParticipant(participant => participant.ResetCursor());
        CustomSkipLogic();
    }

    protected abstract IEnumerator GetRoutine();
    protected virtual void CustomFinishLogic(bool terminating) { }
    protected virtual void CustomSkipLogic() { }

    protected IEnumerator FocusDialogue(CombatParticipant participant, params string[] messages)
    {
        void SetCursorVisible(bool visible)
        {
            if (participant.Cursor != null)
            {
                participant.Cursor.IsEnabled = visible;
                participant.SetCursorHighlighted(visible);
            }
        }

        SetCursorVisible(true);
        yield return GameCamera.Track(participant);
        yield return GameSystems.DialogueRunner.Request(new DialogueBlock(
            participant.Character, participant.Side is CombatSide.Player or CombatSide.Ally, messages));
        SetCursorVisible(false);
    }

    protected IEnumerator FocusReveal(CombatParticipant participant, Directions direction = Directions.None)
    {
        const float TRACK_FINISH_DIST = 10f;
        const float COLOR_LERP_SPEED = 8f;
        const float HANG_DURATION = 0.1f;
        const float REVEAL_OFFSET = 30f;
        const float REVEAL_SPEED = 6f;

        void SetCursorVisible(bool visible)
        {
            if (participant.Cursor != null)
            {
                participant.Cursor.IsEnabled = visible;
            }
        }

        Vector2 target = participant.Battler.Transform.Translation2D;
        Vector2 shift = VisualMap.WorldDirection(direction.Opposite());

        participant.Battler.Sprite.IsEnabled = true;
        participant.Battler.Sprite.Color = Color4f.Transparent;
        participant.Battler.Transform!.Translate(shift * REVEAL_OFFSET);
        participant.Battler.StateLockRequests.Add(TrackedRequestSources.Job_FocusReveal);

        SetCursorVisible(true);
        yield return GameCamera.Track(participant, TRACK_FINISH_DIST);

        Coroutines.Start(Lerp.Color(participant.Battler.Sprite, Color4f.White, COLOR_LERP_SPEED), true);
        participant.Battler.PlayTempAnimation(Animation.AnimationIds.Move);

        yield return Lerp.Position(participant.Battler.Transform, target, REVEAL_SPEED);
        participant.Battler.StateLockRequests.Remove(TrackedRequestSources.Job_FocusReveal);

        yield return Wait.ForSeconds(HANG_DURATION);
        SetCursorVisible(false);
    }
}
