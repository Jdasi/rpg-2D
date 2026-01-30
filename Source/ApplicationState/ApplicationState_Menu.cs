using Aleya;
using Aleya.Audio;
using Aleya.Gfx;
using Aleya.Scene.Components;
using RPG.Audio;
using RPG.Cameras;
using RPG.Core;
using RPG.Core.StateManagement;
using RPG.FX;
using RPG.UI;
using RPG.UI.Elements;
using System.Numerics;

namespace RPG.ApplicationState;

internal class ApplicationState_Menu : FsmState,
    FsmStateAspects.IOnEnter, FsmStateAspects.IOnExit, FsmStateAspects.IOnUpdate, FsmStateAspects.IFinishWithEvent
{
    private readonly UILayerHandle _uiLayer;
    private readonly ParticleSystem _particles;

    public ApplicationState_Menu()
    {
        InitUILayer(out _uiLayer);
        InitParticles(out _particles);

        return;

        void InitUILayer(out UILayerHandle layer)
        {
            const float xPos = 450;
            const float yPosStart = 583;
            const float ySpacing = -70;
            const float btnTextSize = 40;
            Vector2 bounds = new Vector2(220, 40);

            layer = UIManager.CreateLayer();

            var imgBg = layer.AddElement(new UINonBlockerImage("Materials/Menu/Menu_Bg"));
            imgBg.Transform.SetPosition(UICamera.Center);

            var lblVersion = layer.AddElement(new UIText($"version {Application.Version}", 24, Fonts.Default, TextAlignment.RightCentered));
            lblVersion.RelativeZOrder = 1;
            lblVersion.Transform.SetPosition(UICamera.Width - 20, 30);

            var imgButtonLine = layer.AddElement(new UINonBlockerImage("Materials/Menu/Menu_ButtonLine"));
            imgButtonLine.IsEnabled = false;

            var btnContinue = CreateMenuButton(layer, "Continue", 0);

            var btnNewGame = CreateMenuButton(layer, "New Game", 1, UIAudioClips.Blik_19);
            btnNewGame.Interactive = true;
            btnNewGame.PrimaryPressedAction += () => LoadScreen.Transition(() => Finished?.Invoke(ApplicationStateTriggers.GoToGame));

            var btnOptions = CreateMenuButton(layer, "Options", 2);

            var btnQuit = CreateMenuButton(layer, "Quit", 3);
            btnQuit.Interactive = true;
            btnQuit.PrimaryPressedAction += Application.Quit;

            return;

            UIMainMenuButton CreateMenuButton(UILayerHandle layer, string text, int slot, UIAudioClips? clip = null)
            {
                var button = layer.AddElement(new UIMainMenuButton(text, bounds, btnTextSize, clip));
                button.RelativeZOrder = 1;
                button.Transform.SetPosition(xPos, yPosStart + ySpacing * slot);
                button.HoveredAction += hovered =>
                {
                    imgButtonLine!.IsEnabled = hovered;
                    imgButtonLine.Transform.SetPosition(button.Transform.Translation2D);
                };

                return button;
            }
        }

        void InitParticles(out ParticleSystem particleSystem)
        {
            particleSystem = new ParticleSystem(new ParticleSystemSettings
            {
                RenderMask = UICamera.MASK,
                ZOrderOffset = ZOrdering.UI_BASE_CUSTOM,
                Material = new Material("Materials/Square"),
                BoundsWidth = 820,
                BoundsHeight = 90,
                Direction = new Vector2(0, 1),
                MinSpeed = 12,
                MaxSpeed = 24,
                MinDelay = 0.25f,
                MaxDelay = 0.3f,
                MinLifetime = 3f,
                MaxLifetime = 4f,
                MinScale = 0.12f,
                MaxScale = 0.14f,
                AlphaCurve = new Curve(
                [
                    new Vector2(0, 0),
                    new Vector2(0.25f, 1),
                    new Vector2(0.75f, 1),
                    new Vector2(1, 0),
                ]),
                MaxParticles = 13,
            });
            particleSystem.SetPosition(1400, 160);
        }
    }

    public event FsmStateAspects.FinishHandler? Finished;

    public void OnEnter()
    {
        Application.AudioManager.PlayMusic("True Strength");
        GameCamera.UserControlDisableRequests.Add(TrackedRequestSources.ApplicationState_Menu);
    }

    public void OnExit()
    {
        Application.AudioManager.StopCurrentAudioStream();
        GameCamera.UserControlDisableRequests.Remove(TrackedRequestSources.ApplicationState_Menu);

        _uiLayer.Destroy();
        _particles.Cleanup();
    }

    public void OnUpdate()
    {
        _particles.Update();
    }
}
