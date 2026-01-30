using System.Numerics;

namespace RPG.Core;

internal struct CircleBounds
{
    public Vector2 Center
    {
        get => _center;
        set
        {
            Recalculate(value, Radius);
        }
    }

    public float Radius
    {
        get => (float)Math.Sqrt(_radiusSqr);
        set => Recalculate(_center, value);
    }

    private Vector2 _center;
    private float _radiusSqr;

    public void Recalculate(Vector2 center, float radius)
    {
        _center = center;
        _radiusSqr = radius * radius;
    }

    public readonly bool Contains(Vector2 point)
    {
        return Vector2.DistanceSquared(point, _center) < _radiusSqr;
    }
}
