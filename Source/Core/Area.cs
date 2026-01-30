using Aleya.Math;
using System.Collections;

namespace RPG.Core;

internal readonly struct Area : IEnumerable<Vector2i>
{
    public readonly Vector2i BottomLeft { get; }
    public readonly Vector2i TopRight { get; }

    public readonly int GetWidth() => TopRight.X - BottomLeft.X;
    public readonly int GetHeight() => TopRight.Y - BottomLeft.Y;
    public readonly Vector2i GetSize() => new(GetWidth(), GetHeight());
    public readonly Vector2i GetBottomRight() => new(TopRight.X, BottomLeft.Y);
    public readonly Vector2i GetTopLeft() => new(BottomLeft.X, TopRight.Y);
    public readonly Vector2i GetCenter() => new(BottomLeft.X + GetWidth() / 2, BottomLeft.Y + GetHeight() / 2);

    public Area(Vector2i bottomLeft, Vector2i topRight)
    {
        BottomLeft = bottomLeft;
        TopRight = topRight;
    }

    public Area(int x, int y, int width = 0)
    {
        BottomLeft = new Vector2i(x, y);
        TopRight = width > 0
            ? BottomLeft + new Vector2i(width, width)
            : BottomLeft;
    }

    public Area(Vector2i bottomLeft, int size)
        : this(bottomLeft.X, bottomLeft.Y, size)
    {
    }

    public readonly bool Equals(Area other)
    {
        return BottomLeft == other.BottomLeft && TopRight == other.TopRight;
    }

    public override readonly bool Equals(object? obj)
    {
        return obj is Area area && Equals(area);
    }

    public override int GetHashCode()
    {
        return HashCode.Combine(BottomLeft, TopRight);
    }

    public static bool operator ==(Area a, Area b)
    {
        return a.Equals(b);
    }

    public static bool operator !=(Area a, Area b)
    {
        return !a.Equals(b);
    }

    public static Area operator +(Area area, Vector2i offset)
    {
        Vector2i bottomLeft = new(area.BottomLeft.X + offset.X, area.BottomLeft.Y + offset.Y);
        Vector2i topRight = new(area.TopRight.X + offset.X, area.TopRight.Y + offset.Y);

        return new Area(bottomLeft, topRight);
    }

    public readonly IEnumerator<Vector2i> GetEnumerator()
    {
        for (int y = BottomLeft.Y; y <= TopRight.Y; ++y)
        {
            for (int x = BottomLeft.X; x <= TopRight.X; ++x)
            {
                yield return new Vector2i(x, y);
            }
        }
    }

    readonly IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }
}
