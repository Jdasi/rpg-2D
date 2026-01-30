using Aleya;
using Aleya.Gfx;
using Aleya.Scene;
using Aleya.Scene.Components;
using System.Numerics;

namespace RPG.UI.Nodes;

internal class Slider : SceneNode
{
    public float Value
    {
        get => _value;
        set
        {
            if (value < 0 || value > 1
                || _value == value)
            {
                return;
            }

            float x = _baseSize.X * value;
            _foregroundSprite.Dimensions = new Vector2(x, _baseSize.Y);
            _foregroundRoot.Transform.SetPosition(x / 2 - _baseSize.X / 2, 0);

            _value = value;
        }
    }

    public Color4f BackgroundColor
    {
        get => _backgroundSprite.Color;
        set => _backgroundSprite.Color = value;
    }

    public Color4f ForegroundColor
    {
        get => _foregroundSprite.Color;
        set => _foregroundSprite.Color = value;
    }

    public float Border
    {
        set
        {
            value = Math.Max(0, value);
            var baseSize = _foregroundSprite.Dimensions;
            _backgroundSprite.Dimensions = new Vector2(baseSize.X + value, baseSize.Y + value);
        }
    }

    public uint RenderMask
    {
        get => _foregroundSprite.RenderMask;
        set
        {
            _backgroundSprite.RenderMask = value;
            _foregroundSprite.RenderMask = value;
        }
    }

    public int ZOrder
    {
        get => _foregroundSprite.ZOrder;
        set
        {
            _backgroundSprite.ZOrder = value;
            _foregroundSprite.ZOrder = value + 1;
        }
    }

    private readonly SceneNode _foregroundRoot;
    private readonly SpriteComponent _backgroundSprite;
    private readonly SpriteComponent _foregroundSprite;
    private readonly Vector2 _baseSize;

    private float _value;

    public Slider(Vector2 size, float startValue = 0)
        : base("Slider")
    {
        _baseSize = size;

        var backgroundRectSettings = new SpriteSettings(
            new Material(BuiltinMaterials.UntexturedSingleColor),
            size)
        {
            Color = Color4f.White,
            Usage = GpuUsage.Dynamic,
        };

        var foregroundRectSettings = new SpriteSettings(
            new Material(BuiltinMaterials.UntexturedSingleColor),
            size)
        {
            Color = Color4f.White,
            Usage = GpuUsage.Dynamic,
        };

        _backgroundSprite = new SpriteComponent(backgroundRectSettings);
        _foregroundSprite = new SpriteComponent(foregroundRectSettings);

        _foregroundRoot = CreateChildSceneNode("Slider_Foreground");
        _foregroundRoot.AttachComponent(_foregroundSprite);

        AttachComponent(_backgroundSprite);
        Value = startValue;
    }
}
