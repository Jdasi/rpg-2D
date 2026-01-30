using Aleya.Gfx;
using Aleya.Resources;
using Aleya.Scene.Components;
using RPG.Cameras;
using RPG.Core;
using System.Numerics;

namespace RPG.UI.Elements;

internal class UIImage : UIElement
{
    private readonly SpriteComponent _sprite;

    private RectangleBounds _bounds;

    public UIImage(Material material, AtlasRegion region, GpuUsage usage = GpuUsage.Static)
    {
        var textureSize = material.GetTexture(0)!.Dimensions;
        _bounds.Dimensions = (region.UV2 - region.UV1) * textureSize;
        _sprite = new SpriteComponent(new SpriteSettings(
            material,
            _bounds.Dimensions)
        {
            Usage = usage,
            AtlasRegion = region,
            RenderMask = UICamera.MASK,
        });

        AttachComponent(_sprite);
    }

    public UIImage(SpriteSettings settings)
    {
        settings.RenderMask = UICamera.MASK;
        _bounds.Dimensions = settings.Dimensions!.Value;
        _sprite = new SpriteComponent(settings);

        AttachComponent(_sprite);
    }

    public void SetSprite(Material material, AtlasRegion region)
    {
        var textureSize = material.GetTexture(0)!.Dimensions;
        _bounds.Dimensions = (region.UV2 - region.UV1) * textureSize;
        _sprite.Material = material;
        _sprite.AtlasRegion = region;
        _sprite.Dimensions = _bounds.Dimensions;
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
}
