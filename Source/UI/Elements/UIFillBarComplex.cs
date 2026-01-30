using Aleya;
using Aleya.Gfx;
using Aleya.Scene;
using Aleya.Scene.Components;
using RPG.Cameras;
using RPG.Core;
using System.Numerics;

namespace RPG.UI.Elements;

internal class UIFillBarComplex : UIElement
{
    public float Value
    {
        get => _value;
        set
        {
            if (value < 0 || value > 1)
            {
                return;
            }

            SetBarFill(_foregroundSprite, value);
            _potentialSprite.IsEnabled = false;
            _potentialValue = value;
            _value = value;
        }
    }

    public Color4f BackgroundColor
    {
        set => _backgroundSprite.Color = value;
    }

    public Color4f ForegroundColor
    {
        set => _foregroundSprite.Color = value;
    }

    public Color4f PotentialGrowColor
    {
        get => _potentialGrowColor;
        set
        {
            _potentialGrowColor = value;

            if (_potentialValue > _value)
            {
                _potentialSprite.Color = value;
            }
        }
    }

    public Color4f PotentialShrinkColor
    {
        get => _potentialShrinkColor;
        set
        {
            _potentialShrinkColor = value;

            if (_potentialValue < _value)
            {
                _potentialSprite.Color = value;
            }
        }
    }

    private readonly SceneNode _foregroundRoot;
    private readonly SceneNode _potentialRoot;
    private readonly SpriteComponent _backgroundSprite;
    private readonly SpriteComponent _foregroundSprite;
    private readonly SpriteComponent _potentialSprite;

    private RectangleBounds _bounds;
    private Color4f _potentialGrowColor;
    private Color4f _potentialShrinkColor;
    private float _value;
    private float _potentialValue;

    public UIFillBarComplex(Vector2 size, float startValue = 0)
    {
        _bounds.Dimensions = size;

        var settings = new SpriteSettings(
            new Material(BuiltinMaterials.UntexturedSingleColor),
            size)
        {
            Color = Color4f.White,
            Usage = GpuUsage.Dynamic,
            RenderMask = UICamera.MASK,
        };

        _backgroundSprite = new SpriteComponent(settings);
        _foregroundSprite = new SpriteComponent(settings);
        _potentialSprite = new SpriteComponent(settings);

        _foregroundRoot = CreateChildSceneNode("UIFillBarComplex_Foreground");
        _foregroundRoot.AttachComponent(_foregroundSprite);

        _potentialRoot = CreateChildSceneNode("UIFillBarComplex_Potential");
        _potentialRoot.AttachComponent(_potentialSprite);

        AttachComponent(_backgroundSprite);
        Value = startValue;
    }

    public void SetPotentialValue(float value)
    {
        value = Math.Clamp(value, 0, 1);

        bool shrinking = value < _value;
        _potentialSprite.IsEnabled = true;
        _potentialSprite.Color = shrinking ? PotentialShrinkColor : PotentialGrowColor;
        _potentialValue = value;
        
        if (shrinking)
        {
            SetBarFill(_foregroundSprite, value);
            SetBarFill(_potentialSprite, _value);
        }
        else
        {
            SetBarFill(_foregroundSprite, _value);
            SetBarFill(_potentialSprite, value);
        }
    }

    public void ClearPotentialValue()
    {
        Value = _value;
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
        _backgroundSprite.ZOrder = zOrder;
        _foregroundSprite.ZOrder = zOrder + 2;
        _potentialSprite.ZOrder = zOrder + 1;
    }

    private void SetBarFill(SpriteComponent bar, float value)
    {
        float x = _backgroundSprite.Dimensions.X * value;
        bar.Dimensions = new Vector2(x, _backgroundSprite.Dimensions.Y);
        bar.Node!.Transform.SetPosition(x / 2 - _backgroundSprite.Dimensions.X / 2, 0);
    }
}
