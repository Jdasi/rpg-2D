
namespace RPG.Core.StateManagement;

internal abstract class FsmState
{
    public readonly struct TriggerData
    {
        public readonly byte Trigger;
        public readonly byte State;

        public TriggerData(byte trigger, byte state)
        {
            Trigger = trigger;
            State = state;
        }

        public TriggerData(Enum trigger, Enum state)
        {
            Trigger = Convert.ToByte(trigger);
            State = Convert.ToByte(state);
        }
    }

    public const byte INVALID_ID = byte.MaxValue;
    public const byte NO_TRIGGER = byte.MaxValue;
}
