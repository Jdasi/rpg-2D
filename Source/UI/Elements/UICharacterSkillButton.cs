using Aleya;
using Aleya.Gfx;
using Aleya.Resources;
using Aleya.Scene.Components;
using RPG.Cameras;
using RPG.Combat.UI;
using RPG.Core;
using RPG.Skills;
using System.Numerics;

namespace RPG.UI.Elements;

internal class UICharacterSkillButton : UISkillButton
{
    private readonly Atlas _atlas;
    private readonly SpriteComponent _sprBackground;
    private readonly SpriteComponent _sprFrame;
    private readonly SpriteComponent _sprHighlight;
    private readonly SpriteComponent _sprIcon;
    private readonly SpriteComponent _sprOverlay;
    private readonly TextComponent _lblShortcut;
    private readonly TextComponent _lblCooldown;

    private RectangleBounds _bounds;

    public UICharacterSkillButton(
        Material material,
        Atlas atlas,
        int slot)
    {
        _atlas = atlas;
        _bounds.Dimensions = new Vector2(ActionFrame.CHARACTER_SKILL_ELEMENT_BOUND_SIZE_X, ActionFrame.CHARACTER_SKILL_ELEMENT_BOUND_SIZE_Y);
        Vector2 spriteSize = new Vector2(ActionFrame.CHARACTER_SKILL_ELEMENT_SIZE_XY);

        _sprFrame = CreateChildSceneNode("UICharacterSkillButtonFrame").AttachComponent(new SpriteComponent(new SpriteSettings(material, spriteSize)
        {
            RenderMask = UICamera.MASK,
            Usage = GpuUsage.Dynamic,
            AtlasRegion = atlas.At(4),
        }));

        _sprBackground = AttachComponent(new SpriteComponent(new SpriteSettings(material, spriteSize)
        {
            RenderMask = UICamera.MASK,
            AtlasRegion = atlas.At(3),
        }));
        _sprBackground.IsEnabled = false;

        _sprIcon = AttachComponent(new SpriteComponent(new SpriteSettings(new Material(BuiltinMaterials.UntexturedSingleColor), spriteSize * 0.75f)
        {
            RenderMask = UICamera.MASK,
        }));
        _sprIcon.IsEnabled = false;

        _sprOverlay = AttachComponent(new SpriteComponent(new SpriteSettings(material, spriteSize)
        {
            RenderMask = UICamera.MASK,
            Usage = GpuUsage.Dynamic,
            AtlasRegion = atlas.At(2),
        }));
        _sprOverlay.IsEnabled = false;

        _sprHighlight = AttachComponent(new SpriteComponent(new SpriteSettings(material, spriteSize)
        {
            RenderMask = UICamera.MASK,
            Usage = GpuUsage.Dynamic,
            AtlasRegion = atlas.At(1),
        }));
        _sprHighlight.IsEnabled = false;

        _lblCooldown = CreateChildSceneNode("LblCooldown").AttachComponent(new TextComponent(
            font: Fonts.Numbers,
            text: string.Empty,
            fontSize: 68,
            color: Color4f.White,
            alignment: TextAlignment.Center,
            zOrder: 0,
            usage: GpuUsage.Dynamic,
            renderMask: UICamera.MASK));
        _lblCooldown.IsEnabled = false;

        _lblShortcut = CreateChildSceneNode("LblShortcut").AttachComponent(new TextComponent(
            font: Fonts.Numbers,
            text: (slot + 1).ToString(),
            fontSize: 36,
            color: Color4f.White,
            alignment: TextAlignment.Center,
            outlineWidth: 0.05f,
            zOrder: 0,
            renderMask: UICamera.MASK));
        _lblShortcut.Node!.Transform.SetPosition(55, 50);
        _lblShortcut.IsEnabled = false;

        SetHighlightBoosted(false);
    }

    public void SetSkill(SkillConfig skill, int cooldown, bool hasEnoughResources)
    {
        Skill = skill;
        Interactive = true;

        _sprFrame.AtlasRegion = _atlas.At(0);
        _lblShortcut.IsEnabled = true;

        if (skill.IconMaterial != null)
        {
            _sprIcon.Material = skill.IconMaterial;
            _sprIcon.IsEnabled = true;
        }
        else
        {
            _sprIcon.Material = new Material(BuiltinMaterials.UntexturedSingleColor);
            _sprIcon.IsEnabled = false;
        }

        if (cooldown > 0)
        {
            _sprOverlay.Color = new Color4f(0, 0, 0, 0.75f);
        }
        else if (!hasEnoughResources)
        {
            _sprOverlay.Color = new Color4f(0.5f, 0.15f, 0.15f, 0.75f);
        }

        if (cooldown > 0)
        {
            _lblCooldown.Text = cooldown.ToString();
            _lblCooldown.IsEnabled = true;
        }
        else
        {
            _lblCooldown.IsEnabled = false;
        }

        _sprOverlay.IsEnabled = cooldown > 0 || !hasEnoughResources;
    }

    public void ClearSkill()
    {
        _sprFrame.AtlasRegion = _atlas.At(4);
        _sprBackground.IsEnabled = false;
        _sprIcon.IsEnabled = false;
        _sprOverlay.IsEnabled = false;
        _sprHighlight.IsEnabled = false;
        _lblShortcut.IsEnabled = false;
        _lblCooldown.IsEnabled = false;

        SetHighlightBoosted(false);
        SetHighlightEnabled(false);

        Interactive = false;
    }

    public override bool ContainsPoint(Vector2 point)
    {
        if (Skill == null)
        {
            return false;
        }

        return _bounds.Contains(point);
    }

    public override void RecalculateBounds()
    {
        if (Skill == null)
        {
            return;
        }

        _bounds.Recalculate(WorldTransform.Translation2D, _bounds.Dimensions);
    }

    public override void SetHighlightEnabled(bool enabled)
    {
        _sprHighlight.IsEnabled = enabled;
    }

    public void SetHighlightBoosted(bool boosted)
    {
        _sprHighlight.Color = boosted
            ? new Color4f(34, 118, 227)
            : new Color4f(227, 166, 34);
    }

    protected override void OnZOrderChanged(int zOrder)
    {
        _sprBackground.ZOrder = zOrder;
        _sprIcon.ZOrder = zOrder + 1;
        _sprOverlay.ZOrder = zOrder + 2;
        _sprHighlight.ZOrder = zOrder + 3;
        _sprFrame.ZOrder = zOrder + 4;
        _lblCooldown.ZOrder = zOrder + 5;
        _lblShortcut.ZOrder = zOrder + 6;
    }

    protected override void OnUIStateChanged(UIActionElementStates state)
    {
        base.OnUIStateChanged(state);

        switch (UIState)
        {
            case UIActionElementStates.PrimaryPressed:
            {
                _sprFrame.Color = new Color4f(2f, 2f, 1.5f);
                _sprFrame.Transform!.Scale = Vector3.One * 0.96f;
            } break;

            case UIActionElementStates.Hovered:
            {
                _sprFrame.Color = new Color4f(1.5f, 1.5f, 1.5f);
                _sprFrame.Transform!.Scale = Vector3.One;
            } break;

            case UIActionElementStates.Idle:
            {
                _sprFrame.Color = new Color4f(1.1f, 1.1f, 1.1f);
                _sprFrame.Transform!.Scale = Vector3.One;
            } break;
        }
    }
}
