using Aleya;
using Aleya.Gfx;
using Aleya.Resources;
using Aleya.Scene.Components;
using RPG.Cameras;
using System.Numerics;

namespace RPG.UI.Elements;

internal class UINonBlockerImage : UIElement, IColorableComponent
{
    public Color4f Color
    {
        get => _sprite.Color;
        set => _sprite.Color = value;
    }

    private readonly SpriteComponent _sprite;

    public UINonBlockerImage(string path, GpuUsage usage = GpuUsage.Static)
    {
        _sprite = AttachComponent(new SpriteComponent(new SpriteSettings(path)
        {
            RenderMask = UICamera.MASK,
            Usage = usage,
        }));
    }

    public UINonBlockerImage(SpriteSettings settings)
    {
        settings.RenderMask = UICamera.MASK;
        _sprite = AttachComponent(new SpriteComponent(settings));
    }

    public UINonBlockerImage(Material material, AtlasRegion region, GpuUsage usage = GpuUsage.Static)
    {
        var textureSize = material.GetTexture(0)!.Dimensions;
        var dimensions = (region.UV2 - region.UV1) * textureSize;
        _sprite = AttachComponent(new SpriteComponent(new SpriteSettings(
            material,
            dimensions)
        {
            Usage = usage,
            AtlasRegion = region,
            RenderMask = UICamera.MASK,
        }));
    }

    public UINonBlockerImage(Color4f color, Vector2 size)
    {
        _sprite = AttachComponent(new SpriteComponent(new SpriteSettings(
            new Material(BuiltinMaterials.UntexturedSingleColor),
            size)
        {
            RenderMask = UICamera.MASK,
            Usage = GpuUsage.Dynamic,
            Color = color,
        }));
    }

    protected override void OnZOrderChanged(int zOrder)
    {
        _sprite.ZOrder = zOrder;
    }

    public override bool ContainsPoint(Vector2 point) => false;
    public override void RecalculateBounds() { }
}
