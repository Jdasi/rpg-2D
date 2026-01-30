
namespace RPG.Core.JobManagement.Jobs;

/// <summary>
/// A job that asserts the predicate is true before finishing.
/// </summary>
internal class AssertJob : Job
{
    private readonly Func<bool> _predicate;

    public AssertJob(Func<bool> predicate)
    {
        _predicate = predicate;
    }

    protected override void OnUpdate(float dt)
    {
        if (_predicate())
        {
            IsFinished = true;
        }
    }
}
