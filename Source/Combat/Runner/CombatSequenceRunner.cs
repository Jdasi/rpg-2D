using RPG.Combat.AI;
using RPG.Combat.Runner.SequencedEvents;
using RPG.Core;
using RPG.GlobalEvents;

namespace RPG.Combat.Runner;

internal class CombatSequenceRunner
{
    public bool IsRunning => _eventSequence != null || _currentSequencedEvent != null;

    private readonly CombatRunner _runner;
    private readonly NavGrid _grid;

    private Queue<SequencedEvent>? _eventSequence;
    private SequencedEvent? _currentSequencedEvent;
    private bool _hasStarted;

    public CombatSequenceRunner(CombatRunner runner, NavGrid grid)
    {
        _runner = runner;
        _grid = grid;
    }

    public void Cleanup()
    {
        Clear();
    }

    public void Clear()
    {
        if (!IsRunning)
        {
            return;
        }

        _currentSequencedEvent?.Terminate();
        _currentSequencedEvent = null;
        _eventSequence = null;

        _hasStarted = false;
        Events.CombatEventSequenceFinished.Send();
    }

    public void Update()
    {
        if (!IsRunning)
        {
            return;
        }

        if (_currentSequencedEvent == null)
        {
            if (!_hasStarted)
            {
                Events.CombatEventSequenceStarted.Send();
                _hasStarted = true;
            }

            _currentSequencedEvent = _eventSequence!.Dequeue();
            _currentSequencedEvent.SetDependencies(_runner, _grid);

            if (_eventSequence.Count == 0)
            {
                _eventSequence = null;
            }
        }

        _currentSequencedEvent.Update();

        if (_currentSequencedEvent.HasFinished())
        {
            _currentSequencedEvent = null;

            if (_eventSequence == null)
            {
                Events.CombatEventSequenceFinished.Send();
                _hasStarted = false;
            }
        }
    }

    public void AddSequencedEvent(SequencedEvent sequencedEvent)
    {
        Log.Assert(sequencedEvent != null, LogChannel.CombatRunner, $"AddSequencedEvent - event was null");
        _eventSequence ??= [];
        _eventSequence.Enqueue(sequencedEvent);
    }
}
