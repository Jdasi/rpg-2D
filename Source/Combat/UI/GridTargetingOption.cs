using Aleya.Math;
using RPG.Core;

namespace RPG.Combat.UI;

internal class GridTargetingOption
{
    public Directions Direction { get; }
    public HashSet<Vector2i> Coords { get; }

    public GridTargetingOption(Directions direction)
    {
        Direction = direction;
        Coords = [];
    }
}
