
namespace RPG.Core.StateManagement;

internal class Fsm
{
    public delegate FsmState StateFactory();
    public delegate void StateChangeHandler(byte state);

    private readonly struct StateData
    {
        public readonly byte Id;
        public readonly StateFactory Factory;
        public readonly FsmState.TriggerData[]? Triggers;

        public StateData(byte id, StateFactory factory, FsmState.TriggerData[]? triggers)
        {
            Id = id;
            Factory = factory;
            Triggers = triggers;
        }
    }

    public event StateChangeHandler? StateChanged;

    private FsmStateAspects.IOnUpdate? _currentStateUpdate;
    private FsmStateAspects.IOnUpdateWithTrigger? _currentStateUpdateWithTrigger;
    private FsmStateAspects.IOnLateUpdate? _currentStateLateUpdate;
    private FsmStateAspects.IOnExit? _currentStateExit;
    private FsmState.TriggerData[]? _currentTriggerData;

    private List<StateData> _stateDatas;
    private byte _initialState;
    private byte _nextTrigger;
    private byte _state;
    private bool _locked;

    public Fsm()
    {
        _stateDatas = [];
        _initialState = FsmState.INVALID_ID;
        _nextTrigger = FsmState.NO_TRIGGER;
    }

    public void Cleanup()
    {
        _stateDatas = null!;
        _currentStateExit?.OnExit();
        StateChanged?.Invoke(FsmState.INVALID_ID);
    }

    public void AddState(byte id, StateFactory factory, params FsmState.TriggerData[] triggers)
    {
        Log.Assert(!_locked, LogChannel.FSM, "AddState - already locked");
#if DEBUG
        for (int i = 0; i < _stateDatas.Count; ++i)
        {
            Log.Assert(_stateDatas[i].Id != id, LogChannel.FSM, $"Configure - already contained data for state [{id}]");
        }
#endif
        _stateDatas.Add(new StateData(id, factory, triggers));
    }

    public void AddState(Enum id, StateFactory factory, params FsmState.TriggerData[] triggers)
    {
        AddState(Convert.ToByte(id), factory, triggers);
    }

    public void SetInitialState(byte state)
    {
        Log.Assert(!_locked, LogChannel.FSM, "SetInitialState - already locked");
        _initialState = state;
    }

    public void SetInitialState(Enum state)
    {
        SetInitialState(Convert.ToByte(state));
    }

    public void Lock()
    {
        Log.Assert(!_locked, LogChannel.FSM, "Lock - already locked");
        _locked = true;
        _stateDatas.TrimExcess();
    }

    public void Update()
    {
        if (!_locked)
        {
            Lock();
        }

        if (_initialState != FsmState.INVALID_ID)
        {
            Transition(_initialState);
            _initialState = FsmState.INVALID_ID;
        }

        _currentStateUpdate?.OnUpdate();
        byte trigger = _currentStateUpdateWithTrigger?.OnUpdateWithTrigger() ?? FsmState.NO_TRIGGER;
        Log.Assert(trigger == FsmState.NO_TRIGGER || _nextTrigger == FsmState.NO_TRIGGER, LogChannel.FSM,
            $"Update - multiple triggers: trigger = {trigger}, _nextTrigger = {_nextTrigger}");
        _currentStateLateUpdate?.OnLateUpdate();

        if (trigger != FsmState.NO_TRIGGER)
        {
            HandleTrigger(trigger);
        }
        else if (_nextTrigger != FsmState.NO_TRIGGER)
        {
            HandleTrigger(_nextTrigger);
            _nextTrigger = FsmState.NO_TRIGGER;
        }
    }

    private void Transition(byte id)
    {
        CleanupCurrent();
        Activate();
        StateChanged?.Invoke(id);

        return;

        void CleanupCurrent()
        {
            _currentStateExit?.OnExit();
        }

        void Activate()
        {
            int stateIndex = -1;
            for (int i = 0; i < _stateDatas.Count; ++i)
            {
                if (_stateDatas[i].Id == id)
                {
                    stateIndex = i;
                    break;
                }
            }

            Log.Assert(stateIndex >= 0, LogChannel.FSM, $"Activate - no state found with id [{id}]");
            var data = _stateDatas[stateIndex];
            var state = data.Factory.Invoke();

            if (state is FsmStateAspects.IOnEnter onEnter)
            {
                onEnter.OnEnter();
            }

            _currentStateUpdate = state as FsmStateAspects.IOnUpdate;
            _currentStateUpdateWithTrigger = state as FsmStateAspects.IOnUpdateWithTrigger;
            _currentStateLateUpdate = state as FsmStateAspects.IOnLateUpdate;
            _currentStateExit = state as FsmStateAspects.IOnExit;
            _currentTriggerData = data.Triggers;

            if (state is FsmStateAspects.IFinishWithEvent finishWithEvent)
            {
                finishWithEvent.Finished += trigger => HandleTrigger(Convert.ToByte(trigger));
            }

            _state = data.Id;
        }
    }

    private void HandleTrigger(byte trigger)
    {
        if (_currentTriggerData == null)
        {
            return;
        }

        int triggerDataIndex = -1;
        for (int i = 0; i < _currentTriggerData!.Length; ++i)
        {
            if (_currentTriggerData[i].Trigger == trigger)
            {
                triggerDataIndex = i;
                break;
            }
        }

        Log.Assert(triggerDataIndex >= 0, LogChannel.FSM, $"HandleTrigger - no data found for current state and trigger [{trigger}]");
        Transition(_currentTriggerData[triggerDataIndex].State);
    }
}
