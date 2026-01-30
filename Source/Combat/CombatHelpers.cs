using Aleya.Math;
using RPG.Combat.Participants;
using RPG.Core;

namespace RPG.Combat;

internal static class CombatHelpers
{
    public static bool IsFriendly(this CombatSide thisFaction, CombatSide testFaction)
    {
        return thisFaction switch
        {
            CombatSide.Player => testFaction is CombatSide.Player or CombatSide.Ally,
            CombatSide.Ally => testFaction is CombatSide.Ally or CombatSide.Player,
            CombatSide.Enemy => testFaction is CombatSide.Enemy,
            _ => false,
        };
    }

    public static bool IsFriendly(this CombatParticipant a, CombatParticipant? b)
    {
        if (b == null)
        {
            return false;
        }

        return IsFriendly(a.Side, b.Side);
    }

    public static bool IsFriendly(this CombatParticipant a, CombatSide b)
    {
        return a.Side.IsFriendly(b);
    }

    public static Directions CalculateFacing(this Vector2i fromCoord, Vector2i tooCoord)
    {
        if (fromCoord == tooCoord)
        {
            return Directions.None;
        }

        var diff = tooCoord - fromCoord;

        if (Math.Abs(diff.X) > Math.Abs(diff.Y))
        {
            return diff.X > 0 ? Directions.Right : Directions.Left;
        }

        return diff.Y > 0 ? Directions.Up : Directions.Down;
    }

    public static Directions CalculateFacing(this Area fromArea, Vector2i toCoord)
    {
        return CalculateFacing(fromArea.ClosestPoint(toCoord), toCoord);
    }

    public static Directions CalculateFacing(this Area fromArea, Area ToArea)
    {
        var closestToTarget = fromArea.ClosestPoint(ToArea);
        return CalculateFacing(closestToTarget, ToArea.ClosestPoint(closestToTarget));
    }

    public static Directions CalculateFacing(this CombatParticipant fromParticipant, CombatParticipant toParticipant)
    {
        return CalculateFacing(fromParticipant.Area, toParticipant.Area);
    }
}
