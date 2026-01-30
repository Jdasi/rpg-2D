using Aleya.Scene.Components;
using System.Numerics;

namespace RPG.Core.Components;

internal class NodeShakerComponent : Component
{
    private class Request
    {
        public float Progress => (Time.ScaledPlayTime - _startTime) / _duration;
        public float Strength { get; }

        private readonly float _duration;
        private readonly float _startTime;

        public Request(float strength, float duration)
        {
            Strength = strength;
            _duration = duration;
            _startTime = Time.ScaledPlayTime;
        }
    }

    public bool IsShaking => _requests?.Count > 0;

    private readonly Curve _decayCurve;
    private readonly List<Request> _requests;
    private readonly Vector2 _originalLocalPos;

    public NodeShakerComponent(Vector2 originalPos)
    {
        _decayCurve = new Curve();
        _decayCurve.AddPoint(0, 0.2f);
        _decayCurve.AddPoint(0.5f, 1f);
        _decayCurve.AddPoint(1f, 0.5f);

        _requests = new List<Request>();
        _originalLocalPos = originalPos;
    }

    public void ShakeWeak()
    {
        Shake(3, 0.12f);
    }

    public void ShakeMedium()
    {
        Shake(4, 0.12f);
    }

    public void ShakeStrong()
    {
        Shake(5, 0.12f);
    }

    public void Shake(float strength, float duration)
    {
        _requests.Add(new Request(strength, duration));
    }

    public void Update()
    {
        if (!IsShaking
            || Node == null)
        {
            return;
        }

        float strongestShake = -float.MaxValue;

        // find strongest shake
        for (int i = _requests.Count - 1; i >= 0; --i)
        {
            var request = _requests[i];

            if (request.Progress > 1)
            {
                _requests.RemoveAt(i);
                continue;
            }

            float shake = request.Strength * _decayCurve.Evaluate(request.Progress);

            if (shake > strongestShake)
            {
                strongestShake = shake;
            }
        }

        // perform shake
        if (strongestShake > 0)
        {
            Node.Transform.Translation2D = _originalLocalPos + Rand.InsideUnitCircle(strongestShake);
        }

        if (!IsShaking)
        {
            Node.Transform.Translation2D = _originalLocalPos;
        }
    }
}
