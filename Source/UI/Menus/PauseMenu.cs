using Aleya;
using Aleya.Gfx;
using Aleya.Scene.Components;
using RPG.Audio;
using RPG.Cameras;
using RPG.Core;
using RPG.Input;
using RPG.UI.Elements;
using System.Numerics;

namespace RPG.UI.Menus;

internal class PauseMenu
{
    public RequestTracker DisableRequests { get; }

    private readonly UILayerHandle _uiLayerMain;

    public PauseMenu(Action menuAction)
    {
        DisableRequests = new RequestTracker();
        DisableRequests.Toggled += Hide;

        _uiLayerMain = UIManager.CreateLayer(UICreateLayerFlags.StartDisabled);
        InitMainUI();

        return;

        void InitMainUI()
        {
            var bg = _uiLayerMain.AddElement(new UIBlocker(new Color4f(0, 0, 0, 125)));
            bg.Transform.SetPosition(UICamera.Center);
            bg.PrimaryPressedAction += Hide;
            bg.SecondaryPressedAction += Hide;

            var bar = _uiLayerMain.AddElement(new UIImage(new SpriteSettings(
                new Material(BuiltinMaterials.UntexturedSingleColor),
                new Vector2(700, UICamera.Height))
            {
                Color = new Color4f(0, 4, 6),
            }));
            bar.Transform.SetPosition(UICamera.Center);
            bar.RelativeZOrder = 1;

            Vector2 btnScale = new Vector2(450, 80);
            Vector2 btnAnchor = UICamera.Center + new Vector2(0, 150);
            float btnTextSize = 39;

            var btnResume = _uiLayerMain.AddElement(new UITextButton("Resume", btnScale, btnTextSize));
            btnResume.RelativeZOrder = 2;
            btnResume.Transform.SetPosition(btnAnchor);
            btnResume.PrimaryCommittedAction += Hide;

            var btnOptions = _uiLayerMain.AddElement(new UITextButton("Options", btnScale, btnTextSize));
            btnOptions.RelativeZOrder = 2;
            btnOptions.Transform.SetPosition(btnAnchor + new Vector2(0, -110));

            var btnMenu = _uiLayerMain.AddElement(new UITextButton("Menu", btnScale, btnTextSize));
            btnMenu.RelativeZOrder = 2;
            btnMenu.Transform.SetPosition(btnAnchor + new Vector2(0, -220));
            btnMenu.PrimaryCommittedAction += () => LoadScreen.Transition(menuAction);
        }
    }

    public void Cleanup()
    {
        _uiLayerMain.Destroy();
    }

    public void Update()
    {
        if (Application.InputManager.IsKeyboardKeyPressed(Bindings.MENU)
            && LoadScreen.IsFadedOut())
        {
            GameSystems.PauseMenu.Toggle();
        }
    }

    public void Toggle()
    {
        if (_uiLayerMain.IsActive())
        {
            Hide();
        }
        else
        {
            Show();
        }
    }

    public void Show()
    {
        if (DisableRequests.Any
            || _uiLayerMain.IsActive())
        {
            return;
        }

        AudioClipManager.Play(UIAudioClips.Blik_5, 0.1f);
        _uiLayerMain.SetActive(true);
        Time.PauseRequests.Add(TrackedRequestSources.PauseMenu);
    }

    public void Hide()
    {
        if (!_uiLayerMain.IsActive())
        {
            return;
        }

        AudioClipManager.Play(UIAudioClips.Blik_12, 0.1f);
        _uiLayerMain.SetActive(false);
        Time.PauseRequests.Remove(TrackedRequestSources.PauseMenu);
    }
}
