using Aleya;
using Aleya.Scene.Components;
using RPG.Core;

namespace RPG.Core.Components;

internal class SpriteFlasherComponent : Component
{
    private readonly SpriteComponent _sprite;
    private readonly Color4f _startColor;

    private float _timeRemaining;

    public SpriteFlasherComponent(SpriteComponent sprite)
    {
        _sprite = sprite;
        _startColor = sprite.Color;
    }

    public void FlashWhite(float duration)
    {
        Flash(new Color4f(1000f, 1000f, 1000f), duration);
    }

    public void Flash(Color4f color, float duration)
    {
        _sprite.Color = color;
        _timeRemaining = duration;
    }

    public void Update()
    {
        if (_timeRemaining <= 0)
        {
            return;
        }

        _timeRemaining -= Time.ScaledDeltaTime;

        if (_timeRemaining <= 0)
        {
            _sprite.Color = _startColor;
        }
    }
}
