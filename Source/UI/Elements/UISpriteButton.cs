using Aleya;
using Aleya.Gfx;
using Aleya.Resources;
using Aleya.Scene.Components;
using RPG.Audio;
using RPG.Cameras;
using RPG.Core;
using System.Numerics;

namespace RPG.UI.Elements;

internal class UISpriteButton : UIActionElement
{
    public event Action? PrimaryPressedAction;
    public event Action? PrimaryCommittedAction;

    private readonly SpriteComponent _sprite;
    private readonly AtlasRegion? _idleRegion;
    private readonly AtlasRegion? _pressedRegion;

    private RectangleBounds _bounds;
    private TextComponent? _text;
    private float _textPressedShiftY;

    public UISpriteButton(Material material, AtlasRegion idleRegion, AtlasRegion? pressedRegion = null)
    {
        _idleRegion = idleRegion;
        _pressedRegion = pressedRegion;

        var textureSize = material.GetTexture(0)!.Dimensions;
        _bounds.Dimensions = (idleRegion.UV2 - idleRegion.UV1) * textureSize;

        _sprite = AttachComponent(new SpriteComponent(new SpriteSettings(
            material,
            _bounds.Dimensions)
        {
            RenderMask = UICamera.MASK,
            Usage = GpuUsage.Dynamic,
            AtlasRegion = idleRegion,
        }));
    }

    public void InitText(string text, Font? font = null, float size = 24, TextAlignment alignment = TextAlignment.Center, float pressedShiftY = -2)
    {
        _textPressedShiftY = pressedShiftY;

        if (_text == null)
        {
            _text = CreateChildSceneNode("UISPriteButtonText").AttachComponent(new TextComponent(
                font: font ?? Fonts.Default,
                text: text,
                fontSize: size,
                color: Color4f.White,
                alignment: alignment,
                zOrder: 0,
                usage: GpuUsage.Dynamic,
                renderMask: UICamera.MASK));
        }
        else
        {
            _text.Text = text;
        }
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

        if (_text != null)
        {
            _text.ZOrder = zOrder + 1;
        }
    }

    protected override void OnUIStateChanged(UIActionElementStates state)
    {
        switch (state)
        {
            case UIActionElementStates.PrimaryPressed:
            {
                if (_pressedRegion != null)
                {
                    _sprite.AtlasRegion = _pressedRegion.Value;
                }

                if (_text != null)
                {
                    _text.Transform!.Translate(0, _textPressedShiftY);
                }

                _sprite.Color = new Color4f(1.1f, 1.1f, 1.1f);
            } break;

            case UIActionElementStates.Hovered:
            {
                if (_idleRegion != null)
                {
                    _sprite.AtlasRegion = _idleRegion.Value;
                }

                if (_text != null)
                {
                    _text.Transform!.Translation2D = default;
                }

                _sprite.Color = new Color4f(1.2f, 1.2f, 1.2f);
            } break;

            case UIActionElementStates.Idle:
            {
                if (_idleRegion != null)
                {
                    _sprite.AtlasRegion = _idleRegion.Value;
                }

                if (_text != null)
                {
                    _text.Transform!.Translation2D = default;
                }

                _sprite.Color = Color4f.White;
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
