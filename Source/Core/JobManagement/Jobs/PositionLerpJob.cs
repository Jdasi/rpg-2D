using Aleya.Math;
using System.Numerics;

namespace RPG.Core.JobManagement.Jobs;

internal class PositionLerpJob : Job
{
    private readonly Transform _transform;
    private readonly Vector2 _target;
    private readonly float _speed;

    public PositionLerpJob(Transform transform, Vector2 target, float speed)
    {
        _transform = transform;
        _target = target;
        _speed = speed;
    }

    protected override void OnUpdate(float dt)
    {
        if (_transform.Translation2D == _target)
        {
            IsFinished = true;
        }
        else
        {
            _transform.SetPosition(_transform.Translation2D.LerpSafe(_target, _speed * dt));
        }
    }
}
