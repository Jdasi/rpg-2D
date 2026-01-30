using Aleya;
using Aleya.Math;
using Aleya.Scene.Components;
using System.Collections;
using System.Numerics;

namespace RPG.Core.Coroutines;

internal static class Lerp
{
    public static IEnumerator Color(IColorableComponent colorable, Color4f color, float speed, bool scaled = true, bool canCancel = true)
    {
        const float DEFAULT_TOLERANCE = 0.01f;
        bool CloseEnough(float a, float b) => Math.Abs(a - b) <= DEFAULT_TOLERANCE;

        while (!CloseEnough(colorable.Color.R, color.R)
            || !CloseEnough(colorable.Color.G, color.G)
            || !CloseEnough(colorable.Color.B, color.B)
            || !CloseEnough(colorable.Color.A, color.A))
        {
            float step = (scaled ? Time.ScaledDeltaTime : Time.DeltaTime) * speed;

            Color4f c = colorable.Color;
            c.R = float.Lerp(c.R, color.R, step);
            c.G = float.Lerp(c.G, color.G, step);
            c.B = float.Lerp(c.B, color.B, step);
            c.A = float.Lerp(c.A, color.A, step);

            colorable.Color = c;

            yield return null;

            if (canCancel && Coroutines.IsCurrentCancelled())
            {
                yield break;
            }
        }

        colorable.Color = color;
    }

    public static IEnumerator Position(Transform transform, Vector2 target, float speed, bool scaled = true, bool canCancel = true)
    {
        while (transform.Translation2D != target)
        {
            float dt = scaled ? Time.ScaledDeltaTime : Time.DeltaTime;
            transform.SetPosition(transform.Translation2D.LerpSafe(target, speed * dt));

            yield return null;

            if (canCancel && Coroutines.IsCurrentCancelled())
            {
                yield break;
            }
        }
    }
}
