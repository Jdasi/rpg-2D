using Aleya.Math;
using RPG.Combat.AI;
using RPG.Combat.Participants;
using RPG.Combat.Runner.SequencedEvents;
using RPG.Combat.UI;
using RPG.Core;
using RPG.Skills;

namespace RPG.Combat.Runner;

internal class CombatSequenceBuilder
{
    private readonly CombatRunner _runner;
    private readonly NavGrid _grid;
    private readonly Action<SequencedEvent> _addEventAction;

    public CombatSequenceBuilder(CombatRunner runner, NavGrid grid,
        Action<SequencedEvent> addEventAction)
    {
        _runner = runner;
        _grid = grid;
        _addEventAction = addEventAction;
    }

    public CombatSequenceBuilder StartTrackingParticipant(CombatParticipant participant,
        bool waitForFinish = true, float finishDistance = 5)
    {
        _addEventAction(new SequencedEvent_StartTrackingParticipant()
        {
            Participant = participant,
            WaitForFinish = waitForFinish,
            FinishDistance = finishDistance,
        });

        return this;
    }

    public CombatSequenceBuilder StopTrackingParticipant()
    {
        _addEventAction(new SequencedEvent_StopTrackingParticipant());
        return this;
    }

    public CombatSequenceBuilder DoMove(CombatParticipant participant, Area area, int arrivalDist = 0)
    {
        if (participant.Area == area)
        {
            return this;
        }

        var path = _grid.FindPath(participant.Area, area, arrivalDist);
        Log.Assert(path != null, LogChannel.CombatSequenceBuilder, $"DoClosestMove - no path found to coord {area} with arrivalDist {arrivalDist}");

        participant.ActedThisTurn = true;
        
        _addEventAction(new SequencedEvent_MoveParticipant()
        {
            Participant = participant,
            Path = path,
        });

        return this;
    }

    public CombatSequenceBuilder MoveInRange(CombatParticipant user, SkillConfig skill, Area? area)
    {
        if (skill.IsStationary)
        {
            return this;
        }

        if (area == null)
        {
            return this;
        }

        int dist = user.Area.Distance(area);

        if (dist <= skill.Range)
        {
            return this;
        }

        DoMove(user, area.Value, skill.Range);
        return this;
    }

    public CombatSequenceBuilder MoveInRange(CombatParticipant user, SkillConfig skill, GridTargetingResult targetingResult)
    {
        if (skill.IsStationary)
        {
            return this;
        }

        if (skill.Scope is not SkillScopes.Area and not SkillScopes.Summon)
        {
            return this;
        }

        Vector2i coord = user.Area.ClosestPoint(targetingResult.Options[0].Coords);
        int dist = user.Area.Distance(coord);

        if (dist <= skill.Range)
        {
            return this;
        }

        DoMove(user, new Area(coord, coord), skill.Range);
        return this;
    }

    public CombatSequenceBuilder DoSkill(CombatParticipant user, SkillConfig skill, GridTargetingResult? targetingResult, bool boosted = false)
    {
        DoSkillCommonStartEffects(user, skill, null, targetingResult, boosted);

        switch (skill.Scope)
        {
            case SkillScopes.Self:
            {
                _addEventAction(new SequencedEvent_SkillScopeSelf
                {
                    User = user,
                    Skill = skill,
                    Boosted = boosted,
                    TargetingResult = targetingResult,
                });
            } break;

            case SkillScopes.Area:
            {
                _addEventAction(new SequencedEvent_SkillScopeArea
                {
                    User = user,
                    Skill = skill,
                    Boosted = boosted,
                    TargetingResult = targetingResult,
                });
            } break;

            case SkillScopes.Line:
            case SkillScopes.FirstInLine:
            case SkillScopes.AnimeLine:
            {
                _addEventAction(new SequencedEvent_SkillScopeLine
                {
                    User = user,
                    Skill = skill,
                    Boosted = boosted,
                    TargetingResult = targetingResult,
                });
            } break;
        }

        DoSkillCommonEndEffects(skill, boosted);

        return this;
    }

    public CombatSequenceBuilder DoSkill(CombatParticipant user, SkillConfig skill, Area area, bool boosted = false)
    {
        DoSkillCommonStartEffects(user, skill, area, null, boosted);

        switch (skill.Scope)
        {
            case SkillScopes.Creature:
            {
                _runner.TryGetAliveParticipant(area, out var target);
                Log.Assert(target != null, LogChannel.CombatSequenceBuilder, $"DoSkill - target was null");

                _addEventAction(new SequencedEvent_SkillScopeCreature
                {
                    User = user,
                    Target = target,
                    Skill = skill,
                    Boosted = boosted,
                });
            } break;

            case SkillScopes.Summon:
            {
            } break;

            case SkillScopes.Teleport:
            {
            } break;
        }

        DoSkillCommonEndEffects(skill, boosted);

        return this;
    }

    public void DoCustom(SequencedEvent sequencedEvent)
    {
        _addEventAction(sequencedEvent);
    }

    private void DoSkillCommonStartEffects(CombatParticipant user, SkillConfig skill, Area? area, GridTargetingResult? targetingResult, bool boosted)
    {
        user.ActedThisTurn = true;

        if (boosted)
        {
            _addEventAction(new SequencedEvent_FocusFadeIn
            {
                User = user,
                Skill = skill,
                Area = area,
                TargetingResult = targetingResult,
            });
        }
    }

    private void DoSkillCommonEndEffects(SkillConfig skill, bool boosted)
    {
        if (boosted)
        {
            _addEventAction(new SequencedEvent_FocusFadeOut());
        }
    }
}
