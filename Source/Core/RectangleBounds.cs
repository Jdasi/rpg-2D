using System.Numerics;

namespace RPG.Core;

internal struct RectangleBounds
{
    public Vector2 Center
    {
        get => new Vector2((_minX + _maxX) * 0.5f, (_minY + _maxY) * 0.5f);
        set
        {
            Recalculate(value, Dimensions);
        }
    }

    public Vector2 Dimensions
    {
        get => new Vector2(_maxX - _minX, _maxY - _minY);
        set
        {
            Recalculate(Center, value);
        }
    }

    private float _minX;
    private float _maxX;
    private float _minY;
    private float _maxY;

    public void Recalculate(Vector2 center, Vector2 dimensions)
    {
        float halfX = dimensions.X * 0.5f;
        float halfY = dimensions.Y * 0.5f;

        _minX = center.X - halfX;
        _maxX = center.X + halfX;

        _minY = center.Y - halfY;
        _maxY = center.Y + halfY;
    }

    public void Recalculate(Vector2 center, float left, float right, float bottom, float top)
    {
        _minX = center.X + left;
        _maxX = center.X + right;

        _minY = center.Y + bottom;
        _maxY = center.Y + top;
    }

    public readonly bool Contains(Vector2 point)
    {
        return point.X >= _minX && point.X <= _maxX &&
            point.Y >= _minY && point.Y <= _maxY;
    }

    public Vector2 Constrain(Vector2 point)
    {
        float x = Math.Clamp(point.X, _minX, _maxX);
        float y = Math.Clamp(point.Y, _minY, _maxY);

        return new Vector2(x, y);
    }
}
