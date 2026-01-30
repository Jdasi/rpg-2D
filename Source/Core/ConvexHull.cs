using System.Numerics;
using System.Runtime.CompilerServices;

namespace RPG.Core;

internal static class ConvexHull
{
    public static bool IsPointInside(Vector2[] convexHull, Vector2 point)
    {
        int windingNumber = 0;
        int n = convexHull.Length;

        for (int i = 0; i < n; i++)
        {
            Vector2 v1 = convexHull[i];
            Vector2 v2 = convexHull[(i + 1) % n];

            if (v1.Y <= point.Y)
            {
                if (v2.Y > point.Y
                    && IsLeft(v1, v2, point) > 0)
                {
                    ++windingNumber;
                }
            }
            else
            {
                if (v2.Y <= point.Y
                    && IsLeft(v1, v2, point) < 0)
                {
                    --windingNumber;
                }
            }
        }

        return windingNumber != 0;
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    private static float IsLeft(Vector2 a, Vector2 b, Vector2 c)
    {
        return (b.X - a.X) * (c.Y - a.Y) - (c.X - a.X) * (b.Y - a.Y);
    }
}
