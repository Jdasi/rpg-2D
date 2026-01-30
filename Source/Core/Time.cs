using RPG.GlobalEvents;
using System.Diagnostics.CodeAnalysis;

namespace RPG.Core;

internal class Time
{
    public static uint Frame { get; private set; }
    public static float ScaledDeltaTime { get; private set; }
    public static float DeltaTime { get; private set; }
    public static float ScaledPlayTime { get; private set; }
    public static float PlayTime { get; private set; }
    public static bool IsPaused => PauseRequests.Any;
    [NotNull] public static RequestTracker? PauseRequests { get; private set; } = null;

    public Time()
    {
        PauseRequests = new RequestTracker();
        PauseRequests.Toggled += () => Events.GamePauseChanged.Send(PauseRequests.Any);
    }

    public void Update(float deltaTime)
    {
        DeltaTime = deltaTime;
        PlayTime += deltaTime;

        if (IsPaused)
        {
            ScaledDeltaTime = 0;
        }
        else
        {
            ScaledDeltaTime = deltaTime;
            ScaledPlayTime += deltaTime;
        }
    }

    public void LateUpdate()
    {
        ++Frame;
    }
}
