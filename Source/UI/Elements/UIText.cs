using Aleya;
using Aleya.Gfx;
using Aleya.Scene.Components;
using RPG.Cameras;
using System.Numerics;

namespace RPG.UI.Elements;

internal class UIText : UIElement, IColorableComponent
{
    public string Text
    {
        set => _text.Text = value;
    }

    public Color4f Color
    {
        get => _text.Color;
        set => _text.Color = value;
    }

    private readonly TextComponent _text;

    public UIText(string text, float size, Font font, TextAlignment alignment = TextAlignment.Center, float outlineWidth = 0)
    {
        _text = AttachComponent(new TextComponent(
            font: font,
            text: text,
            fontSize: size,
            color: Color4f.White,
            alignment: alignment,
            outlineWidth: outlineWidth,
            zOrder: 0,
            usage: GpuUsage.Dynamic,
            renderMask: UICamera.MASK));
    }

    protected override void OnZOrderChanged(int zOrder)
    {
        _text.ZOrder = zOrder;
    }

    public override bool ContainsPoint(Vector2 point) => false;
    public override void RecalculateBounds() { }
}
