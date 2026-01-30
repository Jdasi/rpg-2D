using Aleya.Scene;
using Aleya.Scene.Components;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;

namespace RPG.Cameras;

internal class UICamera : SceneNode
{
    public const int MASK = 2;

    public static float Width { get; private set; }
    public static float Height { get; private set; }
    public static Vector2 Center { get; private set; }

    [NotNull] private static UICamera? _instance = null;

    private readonly OrthographicCameraComponent _camera;

    public UICamera(float width, float height)
        : base("UICamera")
    {
        _instance = this;
        _camera = AttachComponent(new OrthographicCameraComponent(width, height)
        {
            RenderPriority = 1,
            RenderMask = MASK,
        });

        Width = width;
        Height = height;
        Center = new Vector2(Width, Height) * 0.5f;
        Transform.SetPosition(Center);

        Application.SceneManager.EnableCamera(_camera);
    }

    public static Vector2 GetWorldMousePosition()
    {
        return Application.InputManager.GetWorldMousePosition(_instance._camera);
    }
}
