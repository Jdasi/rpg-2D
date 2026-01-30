using RPG.Core;

namespace RPG.FX.Cinematics;

internal abstract class Cinematic
{
    private bool _hasStarted;
    private bool _hasFinished;

    public bool Run()
    {
        if (!_hasStarted)
        {
            _hasStarted = true;
            OnStart();
        }

        OnUpdate();
        return !_hasFinished;
    }

    public void Terminate()
    {
        if (_hasFinished)
        {
            return;
        }

        _hasFinished = true;
        OnFinish(true);
    }

    public void HandleSkip()
    {
        if (_hasFinished)
        {
            return;
        }

        LoadScreen.Transition(() =>
        {
            OnSkip();
            Finish();
        }, FadeModes.Fast);
    }

    /// <summary> Called when the cinematic first starts. </summary>
    protected virtual void OnStart() { }

    /// <summary> Called when the cinematic finishes. </summary>
    protected virtual void OnFinish(bool terminating) { }

    /// <summary> Called per-update while the cinematic is running. </summary>
    protected virtual void OnUpdate() { }

    /// <summary> Called when the user requests to skip the cinematic. </summary>
    protected virtual void OnSkip() { }

    protected void Finish()
    {
        if (_hasFinished)
        {
            return;
        }

        _hasFinished = true;
        OnFinish(false);
    }
}
