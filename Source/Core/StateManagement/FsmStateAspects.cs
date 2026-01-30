
namespace RPG.Core.StateManagement;

internal static class FsmStateAspects
{
    public interface IOnEnter
    {
        void OnEnter();
    }

    public interface IOnExit
    {
        void OnExit();
    }

    public interface IOnUpdate
    {
        void OnUpdate();
    }

    public interface IOnUpdateWithTrigger
    {
        byte OnUpdateWithTrigger();
    }

    public interface IOnLateUpdate
    {
        void OnLateUpdate();
    }

    public delegate void FinishHandler(Enum trigger);
    public interface IFinishWithEvent
    {
        event FinishHandler? Finished;
    }
}
