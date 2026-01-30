using System.Collections;

namespace RPG.Core.Coroutines;

internal static class Wait
{
    public static IEnumerator ForSeconds(float seconds, bool allowCancel = true)
    {
        float expireTime = Time.ScaledPlayTime + seconds;

        while (Time.ScaledPlayTime < expireTime)
        {
            yield return null;

            if (allowCancel && Coroutines.IsCurrentCancelled())
            {
                yield break;
            }
        }
    }

    public static IEnumerator ForSecondsRealtime(float seconds, bool allowCancel = true)
    {
        float expireTime = Time.PlayTime + seconds;

        while (Time.PlayTime < expireTime)
        {
            yield return null;

            if (allowCancel && Coroutines.IsCurrentCancelled())
            {
                yield break;
            }
        }
    }

    public static IEnumerator ForHandle(ICoroutineHandle handle, bool allowCancel = true)
    {
        while (!handle.IsFinished)
        {
            yield return null;

            if (allowCancel && Coroutines.IsCurrentCancelled())
            {
                yield break;
            }
        }
    }

    public static IEnumerator Until(Func<bool> predicate, bool allowCancel = true)
    {
        while (!predicate())
        {
            yield return null;

            if (allowCancel && Coroutines.IsCurrentCancelled())
            {
                yield break;
            }
        }
    }
}
