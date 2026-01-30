
namespace RPG.Core.JobManagement;

internal abstract class Job
{
    public bool IsFinished { get; protected set; }

    private bool _hasStarted;

    public void Update(float dt)
    {
        if (!_hasStarted)
        {
            OnStart();
            _hasStarted = true;
        }

        if (!IsFinished)
        {
            OnUpdate(dt);
        }
    }


    public void Cancel()
    {
        if (!_hasStarted
            || IsFinished)
        {
            return;
        }

        OnCancel();
    }

    protected virtual void OnStart() { }
    protected abstract void OnUpdate(float dt);
    protected virtual void OnCancel() { }
}
