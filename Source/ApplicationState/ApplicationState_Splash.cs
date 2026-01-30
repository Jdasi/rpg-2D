using Aleya.Input;
using Aleya.Scene.Components;
using RPG.Cameras;
using RPG.Core;
using RPG.Core.Coroutines;
using RPG.Core.StateManagement;
using System.Collections;

namespace RPG.ApplicationState;

internal class ApplicationState_Splash : FsmState,
    FsmStateAspects.IOnEnter, FsmStateAspects.IOnExit, FsmStateAspects.IFinishWithEvent
{
    public event FsmStateAspects.FinishHandler? Finished;

    public void OnEnter()
    {
        GameCamera.UserControlDisableRequests.Add(TrackedRequestSources.ApplicationState_Splash);
        Coroutines.Start(ShowLogos());
    }

    public void OnExit()
    {
        GameCamera.UserControlDisableRequests.Remove(TrackedRequestSources.ApplicationState_Splash);
    }

    private IEnumerator ShowLogos()
    {
        LoadScreen.FadeIn(FadeModes.Instant);
        yield return ShowLogo("Logo_Aleya");
        yield return ShowLogo("Logo_GCG");
        LoadScreen.Transition(() => Finished?.Invoke(ApplicationStateTriggers.GoToMenu));
    }

    private IEnumerator ShowLogo(string name)
    {
        const float LOGO_DURATION = 1.25f;
        const float EXTRA_DURATION = 0.2f;

        yield return Wait.Until(LoadScreen.IsFadedIn);

        SpriteComponent sprLogo = Application.SceneManager.CreateChildSceneNode()
            .AttachComponent(new SpriteComponent($"Materials/Logos/{name}", null));
        sprLogo.Transform!.SetScale(0.35f);

        LoadScreen.FadeOut(FadeModes.Fast);
        yield return Wait.Until(LoadScreen.IsFadedOut);

        float expireTime = Time.PlayTime + LOGO_DURATION;
        yield return Wait.Until(() =>
        {
            if (Application.InputManager.IsKeyboardKeyPressed(Key.Escape)
                || Application.InputManager.IsKeyboardKeyPressed(Key.Space)
                || Application.InputManager.IsKeyboardKeyPressed(Key.Return)
                || Application.InputManager.IsMouseButtonPressed(MouseButton.Left))
            {
                return true;
            }

            return Time.PlayTime >= expireTime;
        });

        LoadScreen.FadeIn(FadeModes.Fast);
        yield return Wait.Until(LoadScreen.IsFadedIn);

        sprLogo.Node!.DetachFromParent();
        yield return Wait.ForSeconds(EXTRA_DURATION);
    }
}
