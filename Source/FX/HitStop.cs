using RPG.Core;

namespace RPG.FX;

internal class HitStop
{
    public bool IsActive => _timer > 0;

    private float _timer;

    public void Trigger(float duration)
    {
        _timer = Math.Max(duration, _timer);
    }

    public void Update()
    {
        if (!IsActive)
        {
            return;
        }

        _timer -= Time.DeltaTime;
    }
}
