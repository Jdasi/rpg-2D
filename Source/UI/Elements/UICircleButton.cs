using Aleya;
using Aleya.Gfx;
using Aleya.Scene.Components;
using RPG.Cameras;
using RPG.Core;
using System.Numerics;

namespace RPG.UI.Elements;

internal class UICircleButton : UIActionElement
{
    public event Action? PrimaryAction;

    private readonly SpriteComponent _circle;

    private CircleBounds _bounds;

    public UICircleButton(float radius)
    {
        _bounds.Radius = radius;
        _circle = new SpriteComponent(
            new SpriteSettings("Materials/Circle", new Vector2(radius, radius) * 2)
        {
            Usage = GpuUsage.Dynamic,
            RenderMask = UICamera.MASK,
        });

        AttachComponent(_circle);
    }

    public override bool ContainsPoint(Vector2 point)
    {
        return _bounds.Contains(point);
    }

    public override void RecalculateBounds()
    {
        _bounds.Recalculate(WorldTransform.Translation2D, _bounds.Radius);
    }

    protected override void OnZOrderChanged(int zOrder)
    {
        _circle.ZOrder = zOrder;
    }

    protected override void OnUIStateChanged(UIActionElementStates state)
    {
        switch (UIState)
        {
            case UIActionElementStates.PrimaryPressed:
            {
                _circle.Color = new Color4f(0.5f, 0.5f, 0.2f);
            } break;

            case UIActionElementStates.Hovered:
            {
                _circle.Color = new Color4f(0.6f, 0.6f, 0.6f);
            } break;

            case UIActionElementStates.Idle:
            {
                _circle.Color = new Color4f(0.5f, 0.5f, 0.5f);
            } break;
        }
    }

    protected override bool HandleUIAction(UIElementActions action)
    {
        switch (action)
        {
            case UIElementActions.PrimaryPressed:
            {
                return true;
            }

            case UIElementActions.PrimaryCommitted:
            {
                PrimaryAction?.Invoke();
                return true;
            }
        }

        return false;
    }
}
