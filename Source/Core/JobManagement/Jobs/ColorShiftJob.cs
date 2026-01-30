using Aleya;
using Aleya.Scene.Components;

namespace RPG.Core.JobManagement.Jobs;

internal class ColorShiftJob : Job
{
    private readonly IColorableComponent _colorable;
    private readonly Color4f _color;
    private readonly float _duration;

    private Color4f _start;
    private float _timer;

    public ColorShiftJob(IColorableComponent colorable, Color4f color, float duration)
    {
        _colorable = colorable;
        _color = color;
        _duration = duration;
    }

    protected override void OnStart()
    {
        _start = _colorable.Color;
    }

    protected override void OnUpdate(float dt)
    {
        _timer += dt;

        if (_timer >= _duration
            || _colorable.Color == _color)
        {
            _colorable.Color = _color;
            IsFinished = true;
        }
        else
        {
            float progress = Math.Clamp(_timer / _duration, 0, 1);

            Color4f color = _colorable.Color;
            color.R = float.Lerp(_start.R, _color.R, progress);
            color.G = float.Lerp(_start.G, _color.G, progress);
            color.B = float.Lerp(_start.B, _color.B, progress);
            color.A = float.Lerp(_start.A, _color.A, progress);

            _colorable.Color = color;
        }
    }
}
