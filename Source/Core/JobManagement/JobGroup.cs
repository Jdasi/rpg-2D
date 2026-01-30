
namespace RPG.Core.JobManagement;

internal class JobGroup
{
    public JobHandle Handle { get; }
    public bool IsFinished => _jobs == null;

    private readonly int _flags;

    private Job[]? _jobs;
    private JobCompletedHandler? _onComplete;
    private byte _sequentialIndex;

    public JobGroup(JobHandle uid, Job[] jobs, JobFlags flags, JobCompletedHandler? onComplete)
    {
        Handle = uid;

        _jobs = jobs;
        _flags = (int)flags;
        _onComplete = onComplete;

        if (_jobs.Length == 1)
        {
            _flags |= (int)JobFlags.Sequential;
        }
    }

    /// <summary>
    /// Process the jobs in this group.
    /// </summary>
    /// <returns>TRUE if still running, otherwise FALSE if finished and should be removed.</returns>
    public bool Run()
    {
        if (IsFinished)
        {
            return false;
        }

        float dt = Bit.IsFlagSet(_flags, (int)JobFlags.Scaled) ? Time.ScaledDeltaTime : Time.DeltaTime;
        bool allFinished = true;

        if (Bit.IsFlagSet(_flags, (int)JobFlags.Sequential))
        {
            _jobs![_sequentialIndex].Update(dt);

            if (_jobs[_sequentialIndex].IsFinished)
            {
                ++_sequentialIndex;
                allFinished = _sequentialIndex >= _jobs.Length;
            }
            else
            {
                allFinished = false;
            }
        }
        else
        {
            for (int i = 0; i < _jobs!.Length; ++i)
            {
                if (_jobs[i].IsFinished)
                {
                    continue;
                }

                _jobs[i].Update(dt);
                allFinished = false;
            }
        }

        if (allFinished)
        {
            _jobs = null;
            _onComplete?.Invoke(Handle);

            return false;
        }

        return true;
    }

    public void Cancel()
    {
        if (IsFinished)
        {
            return;
        }

        if (Bit.IsFlagSet(_flags, (int)JobFlags.Sequential))
        {
            _jobs![_sequentialIndex].Cancel();
        }
        else
        {
            for (int i = 0; i < _jobs!.Length; ++i)
            {
                _jobs[i].Cancel();
            }
        }

        _jobs = null;
    }
}
