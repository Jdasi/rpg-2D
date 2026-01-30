using Aleya.Math;
using RPG.Combat.Participants;
using RPG.Combat.Runner;
using RPG.Core;
using RPG.Skills;

namespace RPG.Combat.UI;

internal class GridTargetingResult
{
    public Directions Direction { get; }
    public IReadOnlyList<GridTargetingOption> Options { get; }

    public GridTargetingResult(Directions direction, IReadOnlyList<GridTargetingOption> options)
    {
        Direction = direction;
        Options = options;
    }

    public CombatParticipant[]? FindTargets(Directions directions, CombatRunner runner, CombatParticipant user, SkillConfig skill)
    {
        HashSet<CombatParticipant>? targets = null;

        for (int i = 0; i < Options.Count; ++i)
        {
            GridTargetingOption option = Options[i];

            if (!directions.HasFlag(option.Direction))
            {
                continue;
            }

            foreach (var coord in option.Coords)
            {
                if (!runner.TryGetValidTarget(coord, user, skill, out var target))
                {
                    continue;
                }

                targets ??= [];
                targets.Add(target);
            }
        }

        if (targets == null)
        {
            return null;
        }

        return [.. targets];
    }

    public Vector2i[]? FindCoords(Directions directions)
    {
        HashSet<Vector2i>? coords = null;

        for (int i = 0; i < Options.Count; ++i)
        {
            GridTargetingOption option = Options[i];

            if (!directions.HasFlag(option.Direction))
            {
                continue;
            }

            foreach (var coord in option.Coords)
            {
                coords ??= [];
                coords.Add(coord);
            }
        }

        if (coords == null)
        {
            return null;
        }

        return [.. coords];
    }
}
