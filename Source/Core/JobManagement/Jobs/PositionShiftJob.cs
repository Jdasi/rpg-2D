using Aleya.Math;
using System.Numerics;

namespace RPG.Core.JobManagement.Jobs;

internal class PositionShiftJob : Job
{
    private readonly Transform _transform;
    private readonly Vector2 _target;
    private readonly float _duration;

    private Vector2 _start;
    private float _timer;

    public PositionShiftJob(Transform transform, Vector2 target, float duration)
    {
        _transform = transform;
        _target = target;
        _duration = duration;
    }

    protected override void OnStart()
    {
        _start = _transform.Translation2D;
    }

    protected override void OnUpdate(float dt)
    {
        _timer += dt;

        if (_timer >= _duration
            || _transform.Translation2D == _target)
        {
            _transform.SetPosition(_target);
            IsFinished = true;
        }
        else
        {
            _transform.SetPosition(Vector2.Lerp(_start, _target, _timer / _duration));
        }
    }
}
