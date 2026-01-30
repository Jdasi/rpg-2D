using Aleya;
using Aleya.Gfx;
using Aleya.Scene.Components;
using RPG.Cameras;
using RPG.Core;
using System.Numerics;

namespace RPG.UI.Elements;

internal class UIBlocker : UIActionElement, IColorableComponent
{
    public Color4f Color
    {
        get => _sprite.Color;
        set => _sprite.Color = value;
    }

    public event Action? PrimaryPressedAction;
    public event Action? SecondaryPressedAction;

    private readonly SpriteComponent _sprite;

    private RectangleBounds _bounds;

    public UIBlocker(Color4f color, Vector2 size)
    {
        _bounds.Dimensions = size;
        _sprite = AttachComponent(new SpriteComponent(new SpriteSettings(
            new Material(BuiltinMaterials.UntexturedSingleColor),
            size)
        {
            RenderMask = UICamera.MASK,
            Usage = GpuUsage.Dynamic,
            Color = color,
        }));
    }

    public UIBlocker(Color4f color)
        : this(color, new Vector2(UICamera.Width, UICamera.Height))
    {
    }

    public override bool ContainsPoint(Vector2 point)
    {
        return _bounds.Contains(point);
    }

    public override void RecalculateBounds()
    {
        _bounds.Recalculate(WorldTransform.Translation2D, _bounds.Dimensions);
    }

    protected override void OnZOrderChanged(int zOrder)
    {
        _sprite.ZOrder = zOrder;
    }

    protected override void OnUIStateChanged(UIActionElementStates state)
    {
    }

    protected override bool HandleUIAction(UIElementActions action)
    {
        switch (action)
        {
            case UIElementActions.PrimaryPressed:
            {
                if (PrimaryPressedAction != null)
                {
                    PrimaryPressedAction?.Invoke();
                    return true;
                }
            } break;

            case UIElementActions.SecondaryPressed:
            {
                if (SecondaryPressedAction != null)
                {
                    SecondaryPressedAction?.Invoke();
                    return true;
                }
            } break;
        }

        return false;
    }
}
