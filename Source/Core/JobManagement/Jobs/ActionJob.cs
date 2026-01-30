
namespace RPG.Core.JobManagement.Jobs;

/// <summary>
/// A job that executes the passed action and finishes.
/// </summary>
internal class ActionJob : Job
{
    private readonly Action _action;

    public ActionJob(Action action)
    {
        _action = action;
    }

    protected override void OnUpdate(float dt)
    {
        _action.Invoke();
        IsFinished = true;
    }
}
