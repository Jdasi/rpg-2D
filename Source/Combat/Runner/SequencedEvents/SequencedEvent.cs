using RPG.Combat.AI;
using System.Diagnostics.CodeAnalysis;

namespace RPG.Combat.Runner.SequencedEvents;

internal abstract class SequencedEvent
{
    [NotNull] protected CombatRunner? Runner { get; private set; } = null;
    [NotNull] protected NavGrid? Grid { get; private set; } = null;

    private bool _hasStarted;
    private bool _hasFinished;

    public void SetDependencies(CombatRunner runner, NavGrid grid)
    {
        Runner = runner;
        Grid = grid;
    }

    public bool HasFinished() => _hasFinished;

    public void Update()
    {
        if (_hasFinished)
        {
            return;
        }

        if (!_hasStarted)
        {
            _hasStarted = true;
            OnStart();
        }

        if (!_hasFinished)
        {
            OnUpdate();
        }
    }

    public void Terminate()
    {
        FinishInternal(true);
    }

    protected void Finish()
    {
        FinishInternal(false);
    }

    protected virtual void OnStart() { }
    protected virtual void OnUpdate() { }
    protected virtual void OnFinish(bool terminating) { }

    private void FinishInternal(bool terminating)
    {
        if (_hasFinished)
        {
            return;
        }

        _hasFinished = true;
        OnFinish(terminating);
    }
}
