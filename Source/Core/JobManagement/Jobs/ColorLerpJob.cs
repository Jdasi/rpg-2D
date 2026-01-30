using Aleya;
using Aleya.Scene.Components;

namespace RPG.Core.JobManagement.Jobs;

internal class ColorLerpJob : Job
{
    private const float DEFAULT_TOLERANCE = 0.01f;

    private readonly IColorableComponent _colorable;
    private readonly Color4f _color;
    private readonly float _speed;
    private readonly float _tolerance;

    public ColorLerpJob(IColorableComponent colorable, Color4f color, float speed, float tolerance = DEFAULT_TOLERANCE)
    {
        _colorable = colorable;
        _color = color;
        _speed = speed;
        _tolerance = tolerance;
    }

    protected override void OnUpdate(float dt)
    {
        if (CloseEnough(_colorable.Color.R, _color.R)
            && CloseEnough(_colorable.Color.G, _color.G)
            && CloseEnough(_colorable.Color.B, _color.B)
            && CloseEnough(_colorable.Color.A, _color.A))
        {
            _colorable.Color = _color;
            IsFinished = true;
        }
        else
        {
            float step = dt * _speed;

            Color4f color = _colorable.Color;
            color.R = float.Lerp(color.R, _color.R, step);
            color.G = float.Lerp(color.G, _color.G, step);
            color.B = float.Lerp(color.B, _color.B, step);
            color.A = float.Lerp(color.A, _color.A, step);

            _colorable.Color = color;
        }

        return;

        bool CloseEnough(float a, float b) => Math.Abs(a - b) <= _tolerance;
    }
}
