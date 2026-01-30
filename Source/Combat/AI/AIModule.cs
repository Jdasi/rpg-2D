using RPG.Combat.Participants;
using RPG.Combat.Runner;
using RPG.Core;
using System.Diagnostics.CodeAnalysis;

namespace RPG.Combat.AI;

internal abstract class AIModule
{
    [NotNull] protected CombatParticipant? Participant { get; private set; } = null;
    [NotNull] protected CombatRunner? Runner { get; private set; } = null;
    [NotNull] protected List<CombatParticipant>? Allies { get; private set; } = null;
    [NotNull] protected List<CombatParticipant>? Hostiles { get; private set; } = null;

    protected virtual float AdvanceFactor => 1f;
    protected virtual float RegroupFactor => 0f;
    protected virtual float SnipeFactor => 0f;

    public void Init(CombatParticipant participant, CombatRunner runner,
        List<CombatParticipant> allies, List<CombatParticipant> hostiles)
    {
        Participant = participant;
        Runner = runner;
        Allies = allies;
        Hostiles = hostiles;
    }

    public bool Run()
    {
        Act();
        return Participant.ActedThisTurn;
    }

    protected virtual bool DetermineDefendDesire() => false;
    protected virtual CombatParticipant? DeterminePrimaryTarget() => null;

    private void Act()
    {
        bool anyHostileNearby = false;
        bool anyHostileThreatening = false;

        foreach (var hostile in Hostiles)
        {
            int distance = Participant.Area.Distance(hostile.Area);

            if (distance <= Participant.Movement
                || distance <= Participant.Character.BasicAttack.Range)
            {
                anyHostileNearby = true;
            }

            if (distance <= hostile.Character.Stats.Speed)
            {
                anyHostileThreatening = true;
            }
        }

        var primaryTarget = DeterminePrimaryTarget();
        bool canUseBasicAttack = Participant.CanUseSkill(Participant.Character.BasicAttack);
        bool wantsToReposition = SnipeFactor > 0 && anyHostileThreatening;
        bool wantsToDefend = primaryTarget == null && Participant.AP >= Runner.SkillDefend.APCost && DetermineDefendDesire();

        List<Area>? moveOptions = Runner.GenerateMoveOptions(Participant, !wantsToDefend && !anyHostileNearby);
        List<Area>? validAttacks = null;

        if (anyHostileNearby)
        {
            moveOptions?.AddRange([Participant.Area, Participant.Area, Participant.Area]);
        }

        if (moveOptions != null)
        {
            Area moveTarget;

            if (primaryTarget != null)
            {
                moveTarget = primaryTarget.Area;

                if (!moveOptions.Contains(moveTarget))
                {
                    moveTarget = Helpers.GetClosestArea(moveOptions, moveTarget);
                }
            }
            else
            {
                List<(int Index, float Score)> scoredMoveOptions = new(moveOptions.Count);

                float bestScore = -float.MaxValue;

                for (int moveOptionIndex = 0; moveOptionIndex < moveOptions.Count; ++moveOptionIndex)
                {
                    float score = ScoreArea(moveOptions[moveOptionIndex]);

                    if (score < bestScore)
                    {
                        continue;
                    }
                    else if (score > bestScore)
                    {
                        scoredMoveOptions.Clear();
                        bestScore = score;
                    }

                    scoredMoveOptions.Add((moveOptionIndex, score));
                }

                moveTarget = moveOptions[scoredMoveOptions[Rand.RollEx(0, scoredMoveOptions.Count)].Index];
            }

            bool wantsToDash = !wantsToDefend && Participant.Area.Distance(moveTarget) > Participant.Movement;
            var sequence = Runner.CreateSequence()
                .StartTrackingParticipant(Participant);

            if (wantsToDash)
            {
                sequence.DoSkill(Participant, Runner.SkillDash, null);
            }

            sequence.DoMove(Participant, moveTarget);

            if (wantsToDefend)
            {
                sequence.DoSkill(Participant, Runner.SkillDefend, null);
            }

            if (!wantsToDash && !wantsToDefend)
            {
                Runner.PopulateAttackOptions(Participant, [moveTarget], Hostiles, ref validAttacks, false);

                if (validAttacks != null)
                {
                    sequence.DoSkill(Participant, Participant.Character.BasicAttack, Rand.Select(validAttacks));
                }
            }

            sequence.StopTrackingParticipant();
        }
        else if (!wantsToDefend && canUseBasicAttack)
        {
            Runner.PopulateAttackOptions(Participant, [Participant.Area], Hostiles, ref validAttacks, false);

            if (validAttacks != null)
            {
                var area = Rand.Select(validAttacks);

                Runner.CreateSequence()
                    .StartTrackingParticipant(Participant)
                    .MoveInRange(Participant, Participant.Character.BasicAttack, area)
                    .DoSkill(Participant, Participant.Character.BasicAttack, area)
                    .StopTrackingParticipant();
            }
        }

        // prevent infinite processing
        Participant.ActedThisTurn = true;
    }

    private float ScoreArea(Area area)
    {
        float score = 0;

        if (AdvanceFactor > 0)
        {
            float advanceScore = 0;

            foreach (var hostile in Hostiles)
            {
                if (!hostile.IsAlive)
                {
                    continue;
                }

                float distance = area.Distance(hostile.Area);
                advanceScore += 10 - distance;

                if (distance == 1)
                {
                    advanceScore += 5;
                }
            }

            score += advanceScore * AdvanceFactor;
        }

        if (RegroupFactor > 0)
        {
            float regroupScore = 0;

            foreach (var ally in Allies)
            {
                if (ally.Id == Participant.Id
                    || !ally.IsAlive)
                {
                    continue;
                }

                if (area.IsNear(ally.Area, Participant.Movement))
                {
                    regroupScore += 5;
                }
            }

            score += regroupScore * RegroupFactor;
        }

        if (SnipeFactor > 0)
        {
            float snipeScore = 0;

            foreach (var hostile in Hostiles)
            {
                if (!hostile.IsAlive)
                {
                    continue;
                }

                float distance = area.Distance(hostile.Area);

                if (distance < Participant.Character.BasicAttack.Range)
                {
                    snipeScore += distance > hostile.Movement
                        ? distance
                        : distance / 2;
                }
            }

            score += snipeScore * SnipeFactor;
        }

        return score;
    }
}
