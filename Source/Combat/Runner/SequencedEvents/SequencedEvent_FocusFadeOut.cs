using RPG.Cameras;
using RPG.Core;

namespace RPG.Combat.Runner.SequencedEvents
{
    internal class SequencedEvent_FocusFadeOut : SequencedEvent
    {
        protected override void OnStart()
        {
            GameCamera.FocusFadeOut();
        }

        protected override void OnUpdate()
        {
            if (!GameCamera.IsFocusFadedOut())
            {
                return;
            }

            if (Time.IsPaused)
            {
                return;
            }

            Finish();
        }

        protected override void OnFinish(bool terminating)
        {
            Runner.ForEachParticipant(participant => participant.SetFocused(false));
        }
    }
}
