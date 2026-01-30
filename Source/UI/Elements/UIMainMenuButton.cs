using Aleya;
using Aleya.Gfx;
using Aleya.Scene.Components;
using RPG.Audio;
using RPG.Cameras;
using RPG.Core;
using System.Numerics;

namespace RPG.UI.Elements;

internal class UIMainMenuButton : UIActionElement
{
    public event Action? PrimaryPressedAction;
    public event Action<bool>? HoveredAction;

    private readonly TextComponent _text;
    private readonly UIAudioClips? _pressedClip;

    private RectangleBounds _bounds;

    public UIMainMenuButton(string str, Vector2 dimensions, float textSize, UIAudioClips? pressedClip)
    {
        _bounds.Dimensions = dimensions;
        _pressedClip = pressedClip;

        _text = AttachComponent(new TextComponent(
            font: Fonts.Default,
            text: str,
            fontSize: textSize,
            color: Color4f.White,
            alignment: TextAlignment.Center,
            zOrder: 0,
            usage: GpuUsage.Dynamic,
            renderMask: UICamera.MASK));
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
        _text.ZOrder = zOrder;
    }

    protected override void OnUIStateChanged(UIActionElementStates state)
    {
        switch (state)
        {
            case UIActionElementStates.PrimaryPressed when Interactive:
            {
                _text.Color = new Color4f(230, 180, 20);
            } break;

            case UIActionElementStates.Hovered when Interactive:
            {
                HoveredAction?.Invoke(true);
                _text.Color = new Color4f(221, 160, 14);
            } break;

            case UIActionElementStates.Idle:
            {
                HoveredAction?.Invoke(false);
                _text.Color = Interactive
                    ? Color4f.White
                    : Color4f.Gray;
            } break;
        }
    }

    protected override bool HandleUIAction(UIElementActions action)
    {
        switch (action)
        {
            case UIElementActions.HoverStart when Interactive:
            {
                AudioClipManager.Play(UIAudioClips.Blik_15);
            } break;

            case UIElementActions.PrimaryPressed when Interactive:
            {
                if (_pressedClip != null)
                {
                    AudioClipManager.Play(_pressedClip.Value);
                }

                PrimaryPressedAction?.Invoke();
                return true;
            }

            case UIElementActions.PrimaryCommitted when Interactive:
            {
                return true;
            }
        }

        return false;
    }
}
