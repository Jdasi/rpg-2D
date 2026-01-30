
using System.Numerics;

namespace RPG.Core;

internal class Curve
{
    private class Point
    {
        public float X { get; }
        public float Y { get; }

        public Point(float x, float y)
        {
            X = x;
            Y = y;
        }
    }

    private readonly List<Point> _points;

    public Curve()
    {
        _points = [];
    }

    public Curve(Vector2[] points)
        : this()
    {
        for (int i = 0; i < points.Length; ++i)
        {
            AddPoint(points[i].X, points[i].Y);
        }
    }

    public void AddPoint(float x, float y)
    {
        Point newPoint = new(x, y);
        _points.Add(newPoint);
    }

    public float Evaluate(float progress)
    {
        // Find the two points that surround x
        Point? point1 = null;
        Point? point2 = null;

        foreach (Point point in _points)
        {
            if (point.X < progress)
            {
                point1 = point;
            }
            else if (point.X == progress)
            {
                return point.Y; // Return the exact match
            }
            else
            {
                point2 = point;
                break;
            }
        }

        // Interpolate the value using linear interpolation
        if (point1 != null && point2 != null)
        {
            float t = (progress - point1.X) / (point2.X - point1.X);
            return point1.Y + t * (point2.Y - point1.Y);
        }

        // Return a default value if x is out of bounds
        return 0.0f;
    }
}
