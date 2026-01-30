using Aleya.Math;
using RPG.Cameras;
using RPG.Characters;
using RPG.Combat.AI;
using RPG.Combat.Conditions;
using RPG.Combat.Participants;
using RPG.Combat.Runner.SequencedEvents;
using RPG.Combat.Scenarios;
using RPG.Combat.VisualMaps;
using RPG.Core;
using RPG.GlobalEvents;
using RPG.Skills;
using System.Diagnostics.CodeAnalysis;

namespace RPG.Combat.Runner;

internal class CombatRunner
{
    public enum Results
    {
        None = 0,

        Proceed,
        Retry,
        Quit,
    }

    public readonly SkillConfig SkillFocus;
    public readonly SkillConfig SkillDefend;
    public readonly SkillConfig SkillDash;

    public bool IsRunningSequence => _sequenceRunner.IsRunning;
    public CombatSide Phase { get; private set; }
    public event Action<Results>? ResultReached;

    private readonly NavGrid _grid;
    private readonly VisualMap _map;
    private readonly List<CombatParticipant> _participants;
    private readonly CombatSequenceRunner _sequenceRunner;
    private readonly AIRunner _aiRunner;
    private readonly CombatScenarioScript _scenario;

    private int _nextParticipantUid;
    private int _roundCounter = -1;

    public CombatRunner(NavGrid grid, VisualMapConfig mapConfig, CombatScenarioScript script)
    {
        _grid = grid;
        _map = Application.SceneManager.AttachChild(new VisualMap(mapConfig, grid));
        _participants = [];
        _sequenceRunner = new CombatSequenceRunner(this, _grid);
        _aiRunner = new AIRunner(this);
        _scenario = script;
        _scenario.SetDependencies(this);

        SkillFocus = AssetManager.LoadSkill(SkillIds.Focus.ToString(), AssetRequestSources.Combat);
        SkillDefend = AssetManager.LoadSkill(SkillIds.Defend.ToString(), AssetRequestSources.Combat);
        SkillDash = AssetManager.LoadSkill(SkillIds.Dash.ToString(), AssetRequestSources.Combat);

        Events.CombatPhaseStarted.CombatRunner = this;
    }

    public void Cleanup()
    {
        foreach (var participant in _participants)
        {
            participant.Cleanup();
        }

        _scenario.Cleanup();
        _map.DetachFromParent();
        _sequenceRunner.Cleanup();

        Events.CombatPhaseStarted.CombatRunner = null;
    }

    public void Start(CombatScenarioConfig scenario)
    {
        GameCamera.UserControlDisableRequests.Add(TrackedRequestSources.CombatRunner_InvalidPhase);

        if (scenario.PartySpawns != null)
        {
            for (int i = 0; i < scenario.PartySpawns.Length; ++i)
            {
                var spawn = scenario.PartySpawns[i];

                if (!GameSystems.PartyManager.TryGetActor(i, out var data))
                {
                    continue;
                }

                RegisterParticipant(data, spawn.Coord, spawn.Facing, CombatSide.Player);
            }
        }

        if (scenario.MobSpawns != null)
        {
            for (int i = 0; i < scenario.MobSpawns.Length; ++i)
            {
                var spawn = scenario.MobSpawns[i];
                var data = AssetManager.CreateMobData(spawn.MobId, AssetRequestSources.Combat);
                data.Init();

                RegisterParticipant(data, spawn.Coord, spawn.Facing, spawn.Side);
            }
        }

        _scenario.Start();
        ResetCamera();
        IncrementPhase();
    }

    public void Update()
    {
        for (int i = 0; i < _participants.Count; ++i)
        {
            _participants[i].Update();
        }

        _sequenceRunner.Update();
        _scenario.PhaseUpdate(_roundCounter, Phase);

        if (_scenario.IsFinished)
        {
            return;
        }

        if (Phase is not CombatSide.Player)
        {
            if (!_aiRunner.Run())
            {
                return;
            }

            IncrementPhase();
        }
    }

    public void SetResult(Results result)
    {
        Log.Assert(result != Results.None, LogChannel.CombatRunner, $"SetResult - passed result was None");
        ResultReached?.Invoke(result);
    }

    public void ResetCamera()
    {
        GameCamera.SetPosition(_map.Center);
        GameCamera.SetDefaultZoom();
    }

    public bool TryGetParticipant(int id, [NotNullWhen(returnValue: true)] out CombatParticipant? participant)
    {
        for (int i = 0; i < _participants.Count; ++i)
        {
            if (_participants[i].Id == id)
            {
                participant = _participants[i];
                return true;
            }
        }

        participant = null;
        return false;
    }

    public bool TryGetParticipant(ActorIds id, [NotNullWhen(returnValue: true)] out CombatParticipant? participant)
    {
        for (int i = 0; i < _participants.Count; ++i)
        {
            if (_participants[i].Character is ActorData actor
                && actor.Id == id)
            {
                participant = _participants[i];
                return true;
            }
        }

        participant = null;
        return false;
    }

    public bool TryGetParticipant(Vector2i coord, [NotNullWhen(returnValue: true)] out CombatParticipant? participant)
    {
        for (int i = 0; i < _participants.Count; ++i)
        {
            if (_participants[i].Area.Contains(coord))
            {
                participant = _participants[i];
                return true;
            }
        }

        participant = null;
        return false;
    }

    public bool TryGetAliveParticipants(Area area, [NotNullWhen(returnValue: true)] out List<CombatParticipant>? participants)
    {
        participants = null;

        for (int i = 0; i < _participants.Count; ++i)
        {
            var participant = _participants[i];

            if (!participant.IsAlive
                || !participant.Area.Overlaps(area))
            {
                continue;
            }

            participants ??= [];
            participants.Add(participant);
        }

        return participants != null;
    }

    public bool TryGetAliveParticipants(CombatSide side, [NotNullWhen(returnValue: true)] out List<CombatParticipant>? participants)
    {
        participants = null;

        for (int i = 0; i < _participants.Count; ++i)
        {
            var participant = _participants[i];

            if (!participant.IsAlive
                || participant.Side != side)
            {
                continue;
            }

            participants ??= [];
            participants.Add(participant);
        }

        return participants != null;
    }

    public bool TryGetAliveHostileParticipants(Area area, CombatSide side, [NotNullWhen(returnValue: true)] out List<CombatParticipant>? participants)
    {
        participants = null;

        for (int i = 0; i < _participants.Count; ++i)
        {
            var participant = _participants[i];

            if (!participant.IsAlive
                || participant.Side.IsFriendly(side)
                || !participant.Area.Overlaps(area))
            {
                continue;
            }

            participants ??= [];
            participants.Add(participant);
        }

        return participants != null;
    }

    public bool TryGetAliveHostileParticipants(CombatSide side, [NotNullWhen(returnValue: true)] out List<CombatParticipant>? participants)
    {
        return TryGetAliveHostileParticipants(_grid.Area, side, out participants);
    }

    public bool TryGetAliveHostileParticipant(Vector2i coord, CombatSide side, [NotNullWhen(returnValue: true)] out CombatParticipant? participant)
    {
        for (int i = 0; i < _participants.Count; ++i)
        {
            var curr = _participants[i];

            if (!curr.IsAlive
                || curr.Side.IsFriendly(side)
                || !curr.Area.Contains(coord))
            {
                continue;
            }

            participant = curr;
            return true;
        }

        participant = null;
        return false;
    }

    public bool TryGetAliveParticipant(Vector2i coord, [NotNullWhen(returnValue: true)] out CombatParticipant? participant)
    {
        for (int i = 0; i < _participants.Count; ++i)
        {
            var curr = _participants[i];

            if (!curr.IsAlive
                || !curr.Area.Contains(coord))
            {
                continue;
            }

            participant = curr;
            return true;
        }

        participant = null;
        return false;
    }

    public bool TryGetAliveParticipant(Area area, [NotNullWhen(returnValue: true)] out CombatParticipant? participant)
    {
        for (int i = 0; i < _participants.Count; ++i)
        {
            var curr = _participants[i];

            if (!curr.IsAlive
                || curr.Area != area)
            {
                continue;
            }

            participant = curr;
            return true;
        }

        participant = null;
        return false;
    }

    public bool TryGetValidTarget(Vector2i? coord, CombatParticipant? user, SkillConfig skill,
        [NotNullWhen(returnValue: true)] out CombatParticipant? target)
    {
        if (coord == null)
        {
            target = null;
            return false;
        }

        if (user == null)
        {
            target = null;
            return false;
        }

        if (!TryGetAliveParticipant(coord.Value, out target))
        {
            return false;
        }

        return IsTargetValidForSkill(user, target, skill);
    }

    public bool IsTargetValidForSkill(CombatParticipant user, CombatParticipant target, SkillConfig skill)
    {
        if (skill.OnlyTargetDowned && !target.IsDowned)
        {
            return false;
        }

        if (!skill.CanTargetSelf && user == target)
        {
            return false;
        }

        if (!skill.CanTargetAlly && target.IsFriendly(user))
        {
            return false;
        }

        if (!skill.CanTargetEnemy && !target.IsFriendly(user))
        {
            return false;
        }

        return true;
    }

    public bool IsAreaOccupied(Area area)
    {
        return TryGetAliveParticipants(area, out _);
    }

    public bool IsCoordOccupied(Vector2i coord)
    {
        return TryGetAliveParticipants(coord.ToArea(), out _);
    }

    public bool IsCoordHostile(Vector2i coord, CombatSide side)
    {
        return TryGetAliveHostileParticipant(coord, side, out _);
    }

    public void IncrementPhase()
    {
        if (_sequenceRunner.IsRunning
            || GameSystems.CinematicManager.IsPlaying()
            || LoadScreen.IsVisible())
        {
            return;
        }

        if (Phase is CombatSide.Invalid)
        {
            GameCamera.UserControlDisableRequests.Remove(TrackedRequestSources.CombatRunner_InvalidPhase);
        }

        ForEachPhaseParticipant(Phase, participant => participant.ConditionManager.Tick(CombatConditionTickTiming.EndOfPhase));
        _scenario.PhaseEnd(_roundCounter, Phase);

        var nextPhase = Phase switch
        {
            CombatSide.Player => CombatSide.Ally,
            CombatSide.Ally => CombatSide.Enemy,
            CombatSide.Enemy => CombatSide.Environment,
            _ => CombatSide.Player,
        };

        ForEachPhaseParticipant(nextPhase, participant =>
        {
            participant.PrepareForTurn();
            participant.ConditionManager.Tick(CombatConditionTickTiming.StartOfPhase);
        });

        if (nextPhase is CombatSide.Player)
        {
            ++_roundCounter;
        }

        _sequenceRunner.AddSequencedEvent(new SequencedEvent_PhaseStart()
        {
            Phase = nextPhase,
        });
    }

    public void UnregisterParticipant(int id)
    {
        for (int i = 0; i < _participants.Count; ++i)
        {
            if (_participants[i].Id != id)
            {
                continue;
            }

            _participants[i].Cleanup();
            _participants.RemoveAt(i);

            break;
        }
    }

    public CombatSequenceBuilder CreateSequence()
    {
        return new CombatSequenceBuilder(this, _grid, _sequenceRunner.AddSequencedEvent);
    }

    public void ClearSequence()
    {
        _sequenceRunner.Clear();
    }

    public List<Area>? GenerateMoveOptions(CombatParticipant participant, bool includeDash = false)
    {
        int movement = includeDash
            ? participant.Movement + participant.Character.Stats.Speed
            : participant.Movement;

        RefreshAreasBlocked(participant);
        return GenerateAreaOptions(participant.Area, movement, NodeFlags.TempPartiallyBlocked);
    }

    public List<Area>? GenerateAreaOptions(Area startArea, int range, NodeFlags blockingFlags = NodeFlags.None)
    {
        List<Area>? validOptions = null;
        Queue<(Area, int)> openSet = new();
        List<Area>? closedSet = [startArea];

        openSet.Enqueue((startArea, 0));

        while (openSet.Count > 0)
        {
            (Area currArea, int steps) = openSet.Dequeue();

            bool anyBlocked = false;

            if (blockingFlags is not NodeFlags.None)
            {
                foreach (Vector2i coord in currArea)
                {
                    if (_grid.IsNodeFlagSet(coord, blockingFlags))
                    {
                        anyBlocked = true;
                        break;
                    }
                }
            }

            if (!anyBlocked)
            {
                if (!currArea.Contains(startArea)
                    &&
                    (validOptions == null
                    || !validOptions.Contains(currArea)))
                {
                    validOptions ??= [];
                    validOptions.Add(currArea);
                }
            }

            if (steps + 1 > range)
            {
                continue;
            }

            for (int i = 0; i < 4; ++i)
            {
                Directions testDir = (Directions)(1 << i);

                if (!_grid.CanTravelFromArea(currArea, testDir))
                {
                    continue;
                }

                Area neighborArea = currArea + testDir.ToCoordAdjustment();
                bool wasVisited = closedSet.Contains(neighborArea);

                if (wasVisited)
                {
                    continue;
                }

                closedSet.Add(neighborArea);
                openSet.Enqueue((neighborArea, steps + 1));
            }
        }

        return validOptions;
    }

    public void PopulateAttackOptions(CombatParticipant participant, IEnumerable<Area>? testAreas,
        IReadOnlyList<CombatParticipant>? hostiles, ref List<Area>? validAttacks, bool checkMovement)
    {
        if (testAreas == null
            || hostiles == null)
        {
            return;
        }

        int basicAttackRange = participant.Character.BasicAttack.Range;

        foreach (var testArea in testAreas)
        {
            if (checkMovement)
            {
                if (testArea.Distance(participant.Area) > participant.Movement)
                {
                    continue;
                }
            }

            for (int i = 0; i < hostiles.Count; ++i)
            {
                if (!hostiles[i].IsAlive)
                {
                    continue;
                }

                Vector2i closestPoint = hostiles[i].Area.ClosestPoint(testArea);
                int dist = closestPoint.Distance(testArea);

                if (dist > basicAttackRange)
                {
                    continue;
                }

                if (validAttacks != null
                    && validAttacks.Contains(hostiles[i].Area))
                {
                    continue;
                }

                validAttacks ??= [];
                validAttacks.Add(hostiles[i].Area);
            }
        }
    }

    public void PopulateSkillOptions(CombatParticipant participant, SkillConfig skill,
        IEnumerable<Area>? testAreas, ref List<Area>? validOptions)
    {
        switch (skill.Scope)
        {
            case SkillScopes.Creature:
            {
                ProcessArea(participant.Area, ref validOptions);

                if (testAreas != null)
                {
                    foreach (var testArea in testAreas)
                    {
                        ProcessArea(testArea, ref validOptions);
                    }
                }
            } break;
        }

        return;

        void ProcessArea(Area testArea, ref List<Area>? validOptions)
        {
            for (int i = 0; i < _participants.Count; ++i)
            {
                var existing = _participants[i];

                if (!existing.IsAlive
                    || existing.Id == participant.Id
                    || existing.Side.IsFriendly(participant.Side)
                    || (validOptions?.Contains(existing.Area) ?? false))
                {
                    continue;
                }

                int dist = existing.Area.Distance(testArea);

                if (dist > skill.Range)
                {
                    continue;
                }

                validOptions ??= [];
                validOptions.Add(existing.Area);
            }
        }
    }

    public void RefreshAreasBlocked(CombatParticipant? participant, bool allowPartialBlocks = true)
    {
        _grid.SetNodeFlag(_grid.Area, NodeFlags.TempBlocked | NodeFlags.TempPartiallyBlocked, false);

        if (participant == null)
        {
            return;
        }

        for (int i = 0; i < _participants.Count; ++i)
        {
            CombatParticipant curr = _participants[i];

            if (!curr.IsAlive)
            {
                continue;
            }

            NodeFlags flag = allowPartialBlocks && curr.Side.IsFriendly(participant.Side)
                ? NodeFlags.TempPartiallyBlocked
                : NodeFlags.TempBlocked;

            _grid.SetNodeFlag(_participants[i].Area, flag, true);
        }

        _grid.SetNodeFlag(participant.Area, NodeFlags.TempBlocked | NodeFlags.TempPartiallyBlocked, false);
    }

    public void ForEachParticipant(Action<CombatParticipant> action)
    {
        for (int i = 0; i < _participants.Count; ++i)
        {
            action(_participants[i]);
        }
    }

    public void ForEachPhaseParticipant(CombatSide phase, Action<CombatParticipant> action)
    {
        if (phase is CombatSide.Invalid)
        {
            return;
        }

        for (int i = 0; i < _participants.Count; ++i)
        {
            if (_participants[i].Side != phase)
            {
                continue;
            }

            action(_participants[i]);
        }
    }

    public bool CanCoordSeeCoord(Vector2i a, Vector2i b)
    {
        Log.Assert(Helpers.IsCoordValid(a, _grid.Size), LogChannel.CombatRunner, $"CanCoordSeeCoord - a was invalid {a}");
        Log.Assert(Helpers.IsCoordValid(b, _grid.Size), LogChannel.CombatRunner, $"CanCoordSeeCoord - b was invalid {b}");

        if (_grid.IsNodeFlagSet(b, NodeFlags.MajorObstacle))
        {
            return false;
        }

        int dx = Math.Abs(b.X - a.X);
        int dy = Math.Abs(b.Y - a.Y);
        int sx = a.X < b.X ? 1 : -1;
        int sy = a.Y < b.Y ? 1 : -1;
        int err = dx - dy;

        while (a.X != b.X || a.Y != b.Y)
        {
            if (_grid.IsNodeFlagSet(a, NodeFlags.MajorObstacle))
            {
                return false;
            }

            int e2 = 2 * err;

            if (e2 > -dy)
            {
                err -= dy;
                a.X += sx;
            }

            if (e2 < dx)
            {
                err += dx;
                a.Y += sy;
            }
        }

        return true;
    }

    public bool CanParticipantSeeCoord(CombatParticipant participant, Vector2i coord)
    {
        Vector2i closestCoord = participant.Area.ClosestPoint(coord);
        return CanCoordSeeCoord(closestCoord, coord);
    }

    public bool AreAllParticipantsSettled()
    {
        for (int i = 0; i < _participants.Count; ++i)
        {
            if (!_participants[i].IsSettled)
            {
                return false;
            }
        }

        return true;
    }

    public int CountSide(CombatSide side)
    {
        int count = 0;

        for (int i = 0; i < _participants.Count; ++i)
        {
            var participant = _participants[i];

            if (!participant.IsAlive
                || participant.Side != side)
            {
                continue;
            }

            ++count;
        }

        return count;
    }

    private CombatParticipant? RegisterParticipant(CharacterData character, Vector2i coord, Directions facing, CombatSide side)
    {
        var area = new Area(coord, coord + new Vector2i(character.Size, character.Size));

        if (!_grid.Area.Contains(area)
            || IsAreaOccupied(area))
        {
            return null;
        }

        var battlerConfig = AssetManager.LoadBattlerConfig(character.BattlerConfigName, AssetRequestSources.Combat);
        var participant = Application.SceneManager.AttachChild(new CombatParticipant(_nextParticipantUid++, character, battlerConfig, area, side, facing));
        participant.Transform.SetPosition(VisualMap.AreaToWorld(participant.Area));
        _participants.Add(participant);

        Events.CombatParticipantRegistered.Send(participant);

        return participant;
    }

    public void OnCombatPhaseStarted(CombatSide phase)
    {
        Phase = phase;
        _scenario.PhaseStart(_roundCounter, phase);

        if (Phase is CombatSide.Ally or CombatSide.Enemy)
        {
            _aiRunner.Init(Phase);
        }
    }
}
