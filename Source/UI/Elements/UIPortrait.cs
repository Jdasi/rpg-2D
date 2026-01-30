using Aleya;
using Aleya.Gfx;
using Aleya.Math;
using Aleya.Scene.Components;
using RPG.Audio;
using RPG.Cameras;
using RPG.Characters;
using RPG.Core;
using RPG.GlobalEvents;
using System.Numerics;

namespace RPG.UI.Elements;

internal class UIPortrait : UIActionElement
{
    public ActorData? Actor { get; private set; }

    private const float BOUNDS_SIZE = 424;

    private readonly Vector2[] _convexHull;
    private readonly float _borderSize;
    private readonly bool _partyFrameMode;

    private readonly SpriteComponent _sprBg;
    private readonly SpriteComponent _sprFg;
    private readonly SpriteComponent _sprHp;
    private readonly TextComponent? _lblHealth;

    private RectangleBounds _fastBounds;
    private SpriteComponent? _sprCharacter;
    private SpriteComponent? _sprHover;
    private int _lastCharacterZOrder;

    public UIPortrait(float borderSize = 1, bool partyFrameMode = false)
    {
        _convexHull = new Vector2[4];
        _borderSize = borderSize;
        _partyFrameMode = partyFrameMode;

        _sprBg = CreateChildSceneNode("UIPortraitBg").AttachComponent(new SpriteComponent(
            new SpriteSettings("Materials/CombatUI/Portraits/PF_B_Bg")
        {
            RenderMask = UICamera.MASK,
            Usage = GpuUsage.Dynamic,
        }));
        
        if (borderSize != 1)
        {
            _sprBg.Node!.Transform.SetScale(borderSize);
        }

        _sprFg = AttachComponent(new SpriteComponent(
            new SpriteSettings("Materials/CombatUI/Portraits/PF_B_Fg")
        {
            RenderMask = UICamera.MASK,
            Usage = GpuUsage.Dynamic,
        }));

        _sprHp = AttachComponent(new SpriteComponent(
            new SpriteSettings("Materials/CombatUI/Portraits/PF_B_Hp")
        {
            RenderMask = UICamera.MASK,
        }));

        if (partyFrameMode)
        {
            _lblHealth = CreateChildSceneNode("UIPortraitHealth").AttachComponent(new TextComponent(
                Fonts.Numbers,
                "-",
                fontSize: 68,
                color: Color4f.White,
                alignment: TextAlignment.Center,
                outlineWidth: 0.2f,
                zOrder: 0,
                usage: GpuUsage.Dynamic,
                renderMask: UICamera.MASK));
            _lblHealth.Transform!.Translate(0, -125);

            _sprHover = AttachComponent(new SpriteComponent(
                new SpriteSettings("Materials/CombatUI/Portraits/PF_B_Hover")
            {
                RenderMask = UICamera.MASK,
                Usage = GpuUsage.Dynamic,
            })
            {
                IsEnabled = false,
                Color = new Color4f(255, 255, 255, 200),
            });
        }
    }

    public void Init(ActorData? actor)
    {
        if (Actor != null
            || actor == null)
        {
            Cleanup();

            if (actor == null)
            {
                return;
            }
        }

        Actor = actor;
        Actor.Stats.HealthChanged += OnParticipantHealthChanged;

        if (actor.PortraitName != null)
        {
            _sprCharacter = CreateChildSceneNode("UIPortraitSprite").AttachComponent(new SpriteComponent(
                new SpriteSettings($"Materials/CombatUI/Portraits/{actor.PortraitName}")
            {
                RenderMask = UICamera.MASK,
                Usage = GpuUsage.Dynamic,
                ZOrder = _lastCharacterZOrder,
            }));
        }

        RefreshHealthEffects();
    }

    public void Cleanup()
    {
        if (Actor == null)
        {
            return;
        }

        Actor.Stats.HealthChanged -= OnParticipantHealthChanged;
        Actor = null;
        RefreshHealthEffects();
        
        if (_sprCharacter != null)
        {
            _sprCharacter.Node!.DetachFromParent();
        }

        if (_lblHealth != null)
        {
            _lblHealth.Node!.DetachFromParent();
        }
    }

    public void SetSelected(bool selected)
    {
        float alpha = selected ? 0.5f : 1;

        if (_sprCharacter != null)
        {
            _sprCharacter.Color = new(_sprCharacter.Color, alpha);
        }

        if (_lblHealth != null)
        {
            _lblHealth.Color = new(_lblHealth.Color, alpha);
        }
    }

    public void SetHovered(bool hovered)
    {
        if (_sprHover != null)
        {
            _sprHover.IsEnabled = hovered;
        }
    }

    public override bool ContainsPoint(Vector2 point)
    {
        if (!_fastBounds.Contains(point))
        {
            return false;
        }

        return ConvexHull.IsPointInside(_convexHull, point);
    }

    public override void RecalculateBounds()
    {
        var center = WorldTransform.Translation2D;
        float scale = BOUNDS_SIZE * _borderSize * Transform.Scale.X;

        Vector2 left    = new Vector2(-0.5f, 0);
        Vector2 top     = new Vector2(0, 0.5f);
        Vector2 right   = new Vector2(0.5f, 0);
        Vector2 bottom  = new Vector2(0, -0.5f);

        _convexHull[0] = center + left * scale;
        _convexHull[1] = center + top * scale;
        _convexHull[2] = center + right * scale;
        _convexHull[3] = center + bottom * scale;

        _fastBounds.Recalculate(center, new Vector2(scale, scale));
    }

    protected override void OnZOrderChanged(int zOrder)
    {
        _sprBg.ZOrder = zOrder;
        _sprFg.ZOrder = zOrder + 1;
        _lastCharacterZOrder = zOrder + 2;
        _sprHp.ZOrder = zOrder + 3;

        if (_sprCharacter != null)
        {
            _sprCharacter.ZOrder = _lastCharacterZOrder;
        }

        if (_sprHover != null)
        {
            _sprHover.ZOrder = _lastCharacterZOrder + 5;
        }

        if (_lblHealth != null)
        {
            _lblHealth.ZOrder = _lastCharacterZOrder + 6;
        }
    }

    protected override void OnUIStateChanged(UIActionElementStates state)
    {
        if (!_partyFrameMode
            || !Interactive)
        {
            return;
        }

        switch (state)
        {
            case UIActionElementStates.Hovered:
            {
                Events.PartyFrameActorHoverChanged.Send(Actor!.Id, true);
                _sprHover!.IsEnabled = true;
            } break;

            case UIActionElementStates.Idle:
            {
                Events.PartyFrameActorHoverChanged.Send(Actor!.Id, false);
                _sprHover!.IsEnabled = false;
            } break;
        }
    }

    protected override bool HandleUIAction(UIElementActions action)
    {
        if (!_partyFrameMode
            || !Interactive)
        {
            return false;
        }

        switch (action)
        {
            case UIElementActions.HoverStart:
            {
                AudioClipManager.Play(UIAudioClips.Blik_6);
            } break;

            case UIElementActions.PrimaryPressed:
            {
                return true;
            }

            case UIElementActions.PrimaryCommitted:
            {
                AudioClipManager.Play(UIAudioClips.Blik_9);
                Events.PartyFrameActorSelected.Send(Actor!.Id);
                return true;
            }
        }

        return false;
    }

    private void RefreshHealthEffects()
    {
        if (Actor != null)
        {
            float damagePercent = 1 - Actor.Stats.HealthPercent;

            _sprBg.Material.SetCustomPixelShaderParameter(CustomPixelShaderParameter.Parameter1, damagePercent);
            _sprHp.Material.SetCustomPixelShaderParameter(CustomPixelShaderParameter.Parameter1, damagePercent);

            if (damagePercent >= 1)
            {
                _sprCharacter!.Color = new Color4f(75, 75, 75);
            }

            if (_lblHealth != null)
            {
                _lblHealth.Text = $"{Actor.Stats.Health}/{Actor.Stats.MaxHP}";
            }
        }
        else
        {
            _sprBg.Material.SetCustomPixelShaderParameter(CustomPixelShaderParameter.Parameter1, 0);
            _sprHp.Material.SetCustomPixelShaderParameter(CustomPixelShaderParameter.Parameter1, 0);
        }
    }

    private void OnParticipantHealthChanged(int amount)
    {
        RefreshHealthEffects();
    }
}
