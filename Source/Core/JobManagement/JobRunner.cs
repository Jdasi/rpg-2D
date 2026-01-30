using System.Diagnostics.CodeAnalysis;

namespace RPG.Core.JobManagement;

internal delegate void JobCompletedHandler(JobHandle handle);

internal class JobRunner
{
    public const JobHandle INVALID_HANDLE = JobHandle.Invalid;

    [NotNull]
    private static JobRunner? _instance = null;

    private readonly List<JobGroup> _jobGroups;

    private JobHandle _nextHandleId;

    public JobRunner()
    {
        _instance = this;
        _jobGroups = [];
    }

    public static JobHandle Add(Job job, JobFlags flags = JobFlags.None, JobCompletedHandler? completedHandler = null)
    {
        return _instance.AddInternal([job], flags, completedHandler);
    }

    public static JobHandle Add(Job[] jobs, JobFlags flags = JobFlags.None, JobCompletedHandler? completedHandler = null)
    {
        return _instance.AddInternal(jobs, flags, completedHandler);
    }

    /// <summary>
    /// Cancels <paramref name="handle"/> and clears the reference.
    /// </summary>
    public static void Cancel(ref JobHandle handle)
    {
        for (int i = 0; i < _instance._jobGroups.Count; ++i)
        {
            if (_instance._jobGroups[i].Handle == handle)
            {
                _instance._jobGroups[i].Cancel();
                break;
            }
        }

        handle = JobHandle.Invalid;
    }

    /// <summary>
    /// Cancels and removes <paramref name="handle"/> but does not clear the reference.
    /// </summary>
    public static void Cancel(JobHandle handle)
    {
        Cancel(ref handle);
    }

    public void Update()
    {
        if (_jobGroups.Count == 0)
        {
            return;
        }

        for (int i = _jobGroups.Count - 1; i >= 0; --i)
        {
            if (_jobGroups[i].Run())
            {
                continue;
            }

            _jobGroups.RemoveAt(i);
        }
    }

    private JobHandle AddInternal(Job[] jobs, JobFlags flags = JobFlags.None, JobCompletedHandler? completedHandler = null)
    {
        var group = new JobGroup(++_instance._nextHandleId, jobs, flags, completedHandler);
        _instance._jobGroups.Add(group);
        return group.Handle;
    }
}
