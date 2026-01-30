using Aleya;
using Aleya.Gfx;
using Aleya.Resources;
using Aleya.Scene.Components;
using RPG.Cameras;
using RPG.Combat.Participants;
using RPG.Combat.UI;
using RPG.Core;
using RPG.Skills;
using System.Numerics;

namespace RPG.UI.Elements;

internal class UIBaseSkillButton : UISkillButton
{
    private readonly Color4f _highlightedColor = new Color4f(250, 225, 95);
    private readonly Color4f _hoveredColor = new Color4f(215, 215, 215);
    private readonly Color4f _idleColor = new Color4f(135, 135, 135);
    private readonly Color4f _backgroundColor = new Color4f(22, 39, 40);

    private readonly SpriteComponent _sprFrame;
    private readonly SpriteComponent _sprBackground;
    private readonly SpriteComponent _sprOverlay;
    private readonly SpriteComponent _sprIcon;

    private CircleBounds _bounds;
    private bool _highlighted;

    public UIBaseSkillButton(
        Material material,
        Atlas atlas,
        SkillConfig skill)
    {
        Skill = skill;

        _bounds.Radius = 28;
        Vector2 spriteSize = new Vector2(ActionFrame.BASE_SKILL_ELEMENT_SIZE_XY);

        _sprFrame = CreateChildSceneNode("UIBaseSkillButtonFrame").AttachComponent(new SpriteComponent(new SpriteSettings(material, spriteSize)
        {
            RenderMask = UICamera.MASK,
            AtlasRegion = atlas.At(4),
            Usage = GpuUsage.Dynamic,
        }));

        _sprBackground = AttachComponent(new SpriteComponent(new SpriteSettings(material, spriteSize)
        {
            RenderMask = UICamera.MASK,
            Color = _backgroundColor,
            AtlasRegion = atlas.At(3),
        }));

        _sprIcon = AttachComponent(new SpriteComponent(new SpriteSettings(material, spriteSize)
        {
            RenderMask = UICamera.MASK,
            Color = new Color4f(232, 179, 46),
            AtlasRegion = atlas.At(Skill.Id switch
            {
                SkillIds.Focus => 0,
                SkillIds.Defend => 1,
                SkillIds.Dash => 2,
                _ => 0,
            })
        }));

        _sprOverlay = CreateChildSceneNode("UIBaseSkillButtonOverlay").AttachComponent(new SpriteComponent(new SpriteSettings(material, spriteSize)
        {
            AtlasRegion = atlas.At(4),
            Usage = GpuUsage.Dynamic,
            RenderMask = UICamera.MASK,
        })
        {
            IsEnabled = false,
        });
        _sprOverlay.Transform!.SetScale(1.03f);
    }

    public void Init(CombatParticipant? participant)
    {
        if (participant?.IsSkillUnavailable(Skill) ?? true)
        {
            _sprOverlay.Color = new Color4f(0, 0, 0, 150);
            _sprOverlay.IsEnabled = true;
        }
        else if (!participant?.HasResourcesForSkill(Skill) ?? false)
        {
            _sprOverlay.Color = new Color4f(100, 25, 25, 200);
            _sprOverlay.IsEnabled = true;
        }
        else
        {
            _sprOverlay.IsEnabled = false;
        }

        Interactive = participant != null;
    }

    public override bool ContainsPoint(Vector2 point)
    {
        return _bounds.Contains(point);
    }

    public override void RecalculateBounds()
    {
        _bounds.Recalculate(WorldTransform.Translation2D, _bounds.Radius);
    }

    protected override void OnZOrderChanged(int zOrder)
    {
        _sprFrame.ZOrder = zOrder;
        _sprBackground.ZOrder = zOrder + 1;
        _sprIcon.ZOrder = zOrder + 2;
        _sprOverlay.ZOrder = zOrder + 3;
    }

    public override void SetHighlightEnabled(bool enabled)
    {
        _highlighted = enabled;
        _sprFrame.Color = enabled ? _highlightedColor : _idleColor;
        _sprFrame.Transform!.Scale = Vector3.One * (enabled ?  1.1f : 1);
    }

    protected override void OnUIStateChanged(UIActionElementStates state)
    {
        base.OnUIStateChanged(state);

        switch (UIState)
        {
            case UIActionElementStates.PrimaryPressed:
            {
                _sprFrame.Color = new Color4f(2f, 2f, 1.5f);
                _sprFrame.Transform!.Scale = Vector3.One;
            } break;

            case UIActionElementStates.Hovered:
            {
                _sprFrame.Color = _highlighted ? _highlightedColor : _hoveredColor;
                _sprFrame.Transform!.Scale = Vector3.One * 1.1f;
            } break;

            case UIActionElementStates.Idle:
            {
                _sprFrame.Color = _highlighted ? _highlightedColor : _idleColor;
                _sprFrame.Transform!.Scale = Vector3.One * (_highlighted ?  1.08f : 1);
            } break;
        }
    }
}
