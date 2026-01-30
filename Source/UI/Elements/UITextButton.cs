using Aleya;
using Aleya.Gfx;
using Aleya.Scene;
using Aleya.Scene.Components;
using RPG.Audio;
using RPG.Cameras;
using RPG.Core;
using System.Numerics;

namespace RPG.UI.Elements;

internal class UITextButton : UIActionElement
{
    public event Action? PrimaryPressedAction;
    public event Action? PrimaryCommittedAction;

    private readonly SceneNode _textRoot;
    private readonly TextComponent _text;
    private readonly SpriteComponent _rectangle;

    private RectangleBounds _bounds;

    public UITextButton(string str, Vector2 dimensions, float textSize, TextAlignment alignment = TextAlignment.Center)
    {
        _bounds.Dimensions = dimensions;
        _textRoot = CreateChildSceneNode("UIButton_Text");

        _text = _textRoot.AttachComponent(new TextComponent(
            font: Fonts.Default,
            text: str,
            fontSize: textSize,
            color: Color4f.White,
            alignment: alignment,
            zOrder: 0,
            usage: GpuUsage.Dynamic,
            renderMask: UICamera.MASK));

        _rectangle = new SpriteComponent(new SpriteSettings(
            new Material(BuiltinMaterials.UntexturedSingleColor),
            dimensions)
        {
            Usage = GpuUsage.Dynamic,
            RenderMask = UICamera.MASK,
        });

        AttachComponent(_rectangle);
    }

    public override bool ContainsPoint(Vector2 point)
    {
        return _bounds.Contains(point);
    }

    public override void RecalculateBounds()
    {
        _bounds.Recalculate(WorldTransform.Translation2D, _bounds.Dimensions);
    }

    public void SetTextScale(float scale)
    {
        _textRoot.Transform.SetScale(scale);
    }

    protected override void OnZOrderChanged(int zOrder)
    {
        _rectangle.ZOrder = zOrder;
        _text.ZOrder = zOrder + 1;
    }

    protected override void OnUIStateChanged(UIActionElementStates state)
    {
        switch (state)
        {
            case UIActionElementStates.PrimaryPressed:
            {
                _rectangle.Color = new Color4f(0.5f, 0.5f, 0.2f);
            } break;

            case UIActionElementStates.Hovered:
            {
                _rectangle.Color = new Color4f(0.6f, 0.6f, 0.6f);
            } break;

            case UIActionElementStates.Idle:
            {
                _rectangle.Color = new Color4f(0.5f, 0.5f, 0.5f);
            } break;
        }
    }

    protected override bool HandleUIAction(UIElementActions action)
    {
        switch (action)
        {
            case UIElementActions.HoverStart:
            {
                AudioClipManager.Play(UIAudioClips.Blik_15);
            } break;

            case UIElementActions.PrimaryPressed:
            {
                PrimaryPressedAction?.Invoke();
                return true;
            }

            case UIElementActions.PrimaryCommitted:
            {
                AudioClipManager.Play(UIAudioClips.Blik_9);
                PrimaryCommittedAction?.Invoke();
                return true;
            }
        }

        return false;
    }
}
