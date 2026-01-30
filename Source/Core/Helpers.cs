using Aleya.Audio;
using Aleya.Math;
using Aleya.Scene;
using System.Numerics;

namespace RPG.Core;

internal static class Helpers
{
    public static float RoundDown(float f)
    {
        if (f >= 0)
        {
            return (float)Math.Floor(f);
        }
        else
        {
            return -(float)Math.Ceiling(Math.Abs(f));
        }
    }

    public static Quaternion CreateRotation(float x, float y, float z)
    {
        return Quaternion.CreateFromYawPitchRoll(x.ToRadians(), y.ToRadians(), z.ToRadians());
    }

    public static void SetRotation(this Transform transform, float x, float y, float z)
    {
        transform.Rotation = CreateRotation(x, y, z);
    }

    public static void SetRotation(this Transform transform, Vector3 rotation)
    {
        transform.SetRotation(rotation.X, rotation.Y, rotation.Z);
    }

    public static float ToRadians(this float degrees)
    {
        return degrees * ((float)Math.PI / 180f);
    }

    public static float ToDegrees(this float radians)
    {
        return radians * (180f / (float)Math.PI);
    }

    public static float DistanceSqr(this Vector2 a, Vector2 b)
    {
        return (a - b).LengthSquared();
    }

    public static Vector2 LerpSafe(this Vector2 from, Vector2 to, float amount, float tolerance = 0.1f)
    {
        float lengthRemaining = from.DistanceSqr(to);

        if (lengthRemaining <= tolerance)
        {
            return to;
        }
        else
        {
            Vector2 step = Vector2.Lerp(from, to, amount);

            if (from.DistanceSqr(step) > lengthRemaining)
            {
                return to;
            }

            if (step.DistanceSqr(to) <= tolerance)
            {
                return to;
            }

            return step;
        }
    }

    public static Vector2 Normalized(this Vector2 v)
    {
        v = Vector2.Normalize(v);
        return v;
    }

    public static Vector3 Normalized(this Vector3 v)
    {
        v = Vector3.Normalize(v);
        return v;
    }

    public static Vector3 ClampMagnitude(this Vector3 v, float length)
    {
        if (v.Length() <= length)
        {
            return v;
        }

        v = v.Normalized();
        v *= length;

        return v;
    }

    public static Vector2i IndexToCoord(int index, int columns)
    {
        return new Vector2i(index % columns, index / columns);
    }

    public static bool IsIndexValid(int index, int length)
    {
        return index >= 0 && index < length;
    }

    public static int CoordToIndex(Vector2i coord, int columns)
    {
        return coord.Y * columns + coord.X;
    }

    public static bool IsCoordValid(Vector2i coord, int columns, int rows)
    {
        if (coord.X < 0 || coord.Y < 0)
        {
            return false;
        }

        if (coord.X >= columns || coord.Y >= rows)
        {
            return false;
        }

        return true;
    }

    public static bool IsCoordValid(Vector2i coord, Vector2i size)
    {
        return IsCoordValid(coord, size.X, size.Y);
    }

    public static bool AreCoordsValid(IEnumerable<Vector2i> coords, Vector2i size)
    {
        foreach (var coord in coords)
        {
            if (!IsCoordValid(coord, size))
            {
                return false;
            }
        }

        return true;
    }

    public static Vector2i ToCoordAdjustment(this Directions direction)
    {
        return direction switch
        {
            Directions.Up => new Vector2i(0, 1),
            Directions.Down => new Vector2i(0, -1),
            Directions.Left => new Vector2i(-1, 0),
            Directions.Right => new Vector2i(1, 0),
            Directions.UpLeft => new Vector2i(-1, 1),
            Directions.UpRight => new Vector2i(1, 1),
            Directions.DownLeft => new Vector2i(-1, -1),
            Directions.DownRight => new Vector2i(1, -1),
            _ => default,
        };
    }

    public static Directions Opposite(this Directions direction)
    {
        return direction switch
        {
            Directions.Up => Directions.Down,
            Directions.Down => Directions.Up,
            Directions.Left => Directions.Right,
            Directions.Right => Directions.Left,
            _ => default,
        };
    }

    public static int ManhattanDistance(Vector2i a, Vector2i b)
    {
        return Math.Abs(a.X - b.X) + Math.Abs(a.Y - b.Y);
    }

    public static int Distance(this Vector2i a, Vector2i b)
    {
        return ManhattanDistance(a, b);
    }

    public static int Distance(this Vector2i a, Area b)
    {
        return ManhattanDistance(a, b.ClosestPoint(a));
    }

    public static float Distance(this Vector2 a, Vector2 b)
    {
        return Vector2.Distance(a, b);
    }

    public static float Distance(this Vector3 a, Vector3 b)
    {
        return Vector3.Distance(a, b);
    }

    public static int Distance(this Area a, Vector2i b)
    {
        return b.Distance(a);
    }

    public static int Distance(this Area a, Area b)
    {
        if (a.Overlaps(b))
        {
            return 0;
        }

        var aClosestPoint = a.ClosestPoint(b);
        var bClosestPoint = b.ClosestPoint(aClosestPoint);

        return Distance(aClosestPoint, bClosestPoint);
    }

    public static int Distance(this Area a, IEnumerable<Vector2i> coords)
    {
        int closestDist = int.MaxValue;

        foreach (var coord in coords)
        {
            int dist = Distance(coord, a);

            if (dist < closestDist)
            {
                closestDist = dist;
            }
        }

        return closestDist;
    }

    public static int DistanceEnvelop(this Area a, Area b)
    {
        bool aSameSizeOrBigger = a.GetWidth() >= b.GetWidth() && a.GetHeight() >= b.GetHeight();
        Log.Assert(aSameSizeOrBigger || (b.GetWidth() >= a.GetWidth() && b.GetHeight() >= a.GetHeight()), LogChannel.Helpers, "DistanceToContains - areas could never envelop each other");

        if (aSameSizeOrBigger)
        {
            if (a.Contains(b))
            {
                return 0;
            }

            var aClosestPoint = a.ClosestPoint(b);
            var bFurthestPoint = b.FurthestPoint(a);

            return bFurthestPoint.Distance(aClosestPoint);
        }

        if (b.Contains(a))
        {
            return 0;
        }

        var aFurthestPoint = a.FurthestPoint(b);
        var bClosestPoint = b.ClosestPoint(a);

        return bClosestPoint.Distance(aFurthestPoint);
    }

    public static int Product(this Vector2i v)
    {
        return v.X * v.Y;
    }

    public static Area ToArea(this Vector2i v)
    {
        return new Area(v, v);
    }

    public static bool Contains(this Area area, Vector2i coord)
    {
        return coord.X >= area.BottomLeft.X && coord.X <= area.TopRight.X
            && coord.Y >= area.BottomLeft.Y && coord.Y <= area.TopRight.Y;
    }

    public static bool Contains(this Area a, Area b)
    {
        return b.BottomLeft.X >= a.BottomLeft.X && b.TopRight.X <= a.TopRight.X
            && b.BottomLeft.Y >= a.BottomLeft.Y && b.TopRight.Y <= a.TopRight.Y;
    }

    public static bool Overlaps(this Area a, Area b)
    {
        return a.BottomLeft.X <= b.TopRight.X && a.TopRight.X >= b.BottomLeft.X
            && a.BottomLeft.Y <= b.TopRight.Y && a.TopRight.Y >= b.BottomLeft.Y;
    }

    public static bool Overlaps(this Area a, IEnumerable<Vector2i> coords)
    {
        foreach (var coord in coords)
        {
            if (a.Contains(coord))
            {
                return true;
            }
        }

        return false;
    }

    public static Vector2i ClosestPoint(this Area area, Vector2i coord)
    {
        int x = Math.Max(area.BottomLeft.X, Math.Min(area.TopRight.X, coord.X));
        int y = Math.Max(area.BottomLeft.Y, Math.Min(area.TopRight.Y, coord.Y));

        return new Vector2i(x, y);
    }

    public static Vector2i ClosestPoint(this Area a, Area b)
    {
        int x, y;

        if (b.BottomLeft.X < a.BottomLeft.X)
        {
            x = a.BottomLeft.X;
        }
        else if (b.BottomLeft.X > a.TopRight.X)
        {
            x = a.TopRight.X;
        }
        else
        {
            // The two areas overlap in the X dimension
            x = a.ClosestPoint(b.GetCenter()).X;
        }

        if (b.BottomLeft.Y < a.BottomLeft.Y)
        {
            y = a.BottomLeft.Y;
        }
        else if (b.BottomLeft.Y > a.TopRight.Y)
        {
            y = a.TopRight.Y;
        }
        else
        {
            // The two areas overlap in the Y dimension
            y = a.ClosestPoint(b.GetCenter()).Y;
        }

        return new Vector2i(x, y);
    }

    public static Vector2i ClosestPoint(this Area a, IEnumerable<Vector2i> coords)
    {
        int closestDist = int.MaxValue;
        Vector2i closestCoord = default;

        foreach (var coord in coords)
        {
            int dist = a.Distance(coord);

            if (dist < closestDist)
            {
                closestDist = dist;
                closestCoord = coord;
            }
        }

        return closestCoord;
    }

    public static Vector2i FurthestPoint(this Area a, Area b)
    {
        int x, y;

        if (a.BottomLeft.X < b.BottomLeft.X)
        {
            x = a.BottomLeft.X;
        }
        else if (a.TopRight.X > b.TopRight.X)
        {
            x = a.TopRight.X;
        }
        else
        {
            // The two areas overlap in the X dimension
            x = a.BottomLeft.X <= b.BottomLeft.X
                ? a.BottomLeft.X
                : a.TopRight.X;
        }

        if (a.BottomLeft.Y < b.BottomLeft.Y)
        {
            y = a.BottomLeft.Y;
        }
        else if (a.TopRight.Y > b.TopRight.Y)
        {
            y = a.TopRight.Y;
        }
        else
        {
            // The two areas overlap in the Y dimension
            y = a.BottomLeft.Y <= b.BottomLeft.Y
                ? a.BottomLeft.Y
                : a.TopRight.Y;
        }

        return new Vector2i(x, y);
    }

    public static bool IsNear(this Area a, Vector2i b, int dist = 1)
    {
        if (dist == 0)
        {
            return false;
        }

        return a.ClosestPoint(b).Distance(b) <= dist;
    }

    public static bool IsNear(this Area a, Area b, int dist = 1)
    {
        return a.ClosestPoint(b).Distance(b) <= dist;
    }

    public static Vector2i Project(this Vector2i coord, Directions direction, int dist = 1)
    {
        Vector2i adjustment = direction.ToCoordAdjustment();
        return dist != 1
            ? coord + adjustment * dist
            : coord + adjustment;
    }

    public static Area Project(this Area area, Directions direction, int dist = 1)
    {
        if (direction is Directions.None)
        {
            return area;
        }

        Vector2i adjustment = direction.ToCoordAdjustment();
        return dist != 1
            ? area + adjustment * dist
            : area + adjustment;
    }

    public static Area GetClosestArea(IEnumerable<Area> sources, Area target)
    {
        Area closestArea = default;
        int closestDist = int.MaxValue;

        foreach (var area in sources)
        {
            int dist = area.Distance(target);

            if (dist < closestDist)
            {
                closestDist = dist;
                closestArea = area;
            }
        }

        return closestArea;
    }

    public static bool IsFlipped(this SceneNode node)
    {
        return node.Transform.Scale.X < 0;
    }

    public static void SetFlipped(this SceneNode node, bool flipped)
    {
        if (node.IsFlipped() == flipped)
        {
            return;
        }

        node.Transform.SetScale(flipped ? -1 : 1, node.Transform.Scale.Y);
    }

    public static int Map(this int value, int aMin, int aMax, int bMin, int bMax)
    {
        // Ensure the value is within the range of A
        value = Math.Clamp(value, aMin, aMax);

        // Calculate the relative position in the range of A
        double relativePosition = (double)(value - aMin) / (aMax - aMin);

        // Map the relative position to the range of B
        int mappedValue = bMin + (int)(relativePosition * (bMax - bMin));

        return mappedValue;
    }

    public static float Map(this float value, float aMin, float aMax, float bMin, float bMax)
    {
        // Ensure the value is within the range of A
        value = Math.Clamp(value, aMin, aMax);

        // Calculate the relative position in the range of A
        float relativePosition = (value - aMin) / (aMax - aMin);

        // Map the relative position to the range of B
        float mappedValue = bMin + (relativePosition * (bMax - bMin));

        return mappedValue;
    }

    public static float Lerp(float start, float end, float t)
    {
        return start + Clamp01(t) * (end - start);
    }

    public static float Clamp01(float value)
    {
        return (value < 0f) ? 0f : (value > 1f) ? 1f : value;
    }

    public static int[] ParseStringFrames(string str)
    {
        const char SEPARATOR = ',';
        string[] frameSpecs = str.Split(SEPARATOR);

        List<int>? frames = null;

        for (int i = 0; i < frameSpecs.Length; ++i)
        {
            if (!int.TryParse(frameSpecs[i], out var frame))
            {
                continue;
            }

            frames ??= [];
            frames.Add(frame);
        }

        Log.Assert(frames != null, LogChannel.Game, $"[Helpers] ParseStringFrames - failed to parse string: {str}");
        return [..frames];
    }

    public static void PlayMusic(this AudioManager audioManager, string name, int fadeTimeMs = 0, float volume = 0.3f)
    {
        audioManager.SetAudioStream(new AudioStream($"Music/{name}.ogg"), loops: -1, fadeTimeMs: fadeTimeMs);
        audioManager.SetAudioStreamVolume(volume);
    }
}
