
namespace RPG.Core.JobManagement.Jobs;

/// <summary>
/// A job which waits for the duration, and optionally another Job, before finishing.
/// </summary>
internal class DelayJob : Job
{
    private readonly float _delay;
    private readonly Job? _job;

    private float _timer;

    public DelayJob(float duration, Job? job = null)
    {
        _delay = duration;
        _job = job;
    }

    protected override void OnUpdate(float dt)
    {
        if (_timer < _delay)
        {
            _timer += dt;

            if (_timer < _delay)
            {
                return;
            }
        }

        _job?.Update(dt);

        if (_job == null
            || _job.IsFinished)
        {
            IsFinished = true;
        }
    }

    protected override void OnCancel()
    {
        if (_timer < _delay)
        {
            return;
        }

        _job?.Cancel();
    }
}
