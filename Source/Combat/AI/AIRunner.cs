using RPG.Characters;
using RPG.Combat.AI.Modules;
using RPG.Combat.Participants;
using RPG.Combat.Runner;
using RPG.Core;

namespace RPG.Combat.AI;

internal class AIRunner
{
    private readonly CombatRunner _combatRunner;

    private List<CombatParticipant>? _participants;
    private List<CombatParticipant>? _hostiles;

    private AIModule? _currentModule;
    private int _nextParticipantIndex;

    public AIRunner(CombatRunner combatRunner)
    {
        _combatRunner = combatRunner;
    }

    public void Init(CombatSide phase)
    {
        Log.Assert(phase is not CombatSide.Player, LogChannel.AIRunner, "Init - phase was Player");

        if (_combatRunner.TryGetAliveParticipants(phase, out _participants))
        {
            _combatRunner.TryGetAliveHostileParticipants(phase, out _hostiles);
        }

        _nextParticipantIndex = 0;
    }

    public bool Run()
    {
        if (_participants == null
            || _hostiles == null)
        {
            return true;
        }

        if (_combatRunner.IsRunningSequence)
        {
            return false;
        }

        if (_currentModule == null)
        {
            while (_nextParticipantIndex < _participants.Count)
            {
                if (!_participants[_nextParticipantIndex].ActedThisTurn)
                {
                    break;
                }

                ++_nextParticipantIndex;
            }

            if (_nextParticipantIndex >= _participants.Count)
            {
                _participants = null;
                return true;
            }

            var participant = _participants[_nextParticipantIndex];
            var mob = participant.Character as MobData;
            Log.Assert(mob != null, LogChannel.AIRunner, $"Run - participant {participant.Name} was not a mob");

            _currentModule = mob.Archetype switch
            {
                CharacterArchetypes.Defender => new AIModule_Defender(),
                CharacterArchetypes.Striker => new AIModule_Striker(),
                CharacterArchetypes.Ranger => new AIModule_Ranger(),
                CharacterArchetypes.Magi => new AIModule_Magi(),
                _ => null
            };

            Log.Assert(_currentModule != null, LogChannel.AIRunner, $"Run - no matching module for archetype: {mob.Archetype}");
            _currentModule.Init(participant, _combatRunner, _participants, _hostiles);
        }

        if (_currentModule.Run())
        {
            _currentModule = null;
        }

        return false;
    }
}
