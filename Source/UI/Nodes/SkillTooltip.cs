using Aleya;
using Aleya.Gfx;
using Aleya.Scene;
using Aleya.Scene.Components;
using RPG.Cameras;
using RPG.Core;
using RPG.Skills;
using System.Numerics;

namespace RPG.UI.Nodes;

internal class SkillTooltip
{
    private const float WIDTH = 390;
    private const float HEIGHT_NAME_HEADER = 60;
    private const float HEIGHT_BODY = 190;
    private const float HEIGHT_BOOST_FOOTER = 60;

    private readonly SceneNode _root;
    private readonly TextComponent _lblName;
    private readonly TextComponent _lblDescription;
    private readonly TextComponent _lblCooldown;
    private readonly TextComponent _lblRange;
    private readonly TextComponent _lblCost;

    private TextComponent? _lblBoostTooer;
    private SpriteComponent? _sprBoostFooter;

    private SkillIds _lastSkillId;

    public SkillTooltip()
    {
        _root = Application.SceneManager.CreateChildSceneNode("SkillTooltip");
        _root.IsEnabled = false;

        var header = CreateSquare(_root, HEIGHT_NAME_HEADER, new Color4f(37, 70, 79, 245)).Node!;
        header.Name = "SkillTooltipHeader";
        header.Transform.Translate(0, (HEIGHT_BODY + HEIGHT_BOOST_FOOTER) * 0.5f);

        _lblName = CreateText(header, 28, Color4f.White);
        _lblName.Node!.Name = "SkillTooltipName";

        var body = CreateSquare(_root, HEIGHT_BODY, new Color4f(0, 0, 0, 245)).Node!;

        _lblDescription = CreateText(body, 20, Color4f.White);
        _lblDescription.Node!.Name = "SkillTooltipDescription";
        _lblDescription.Transform!.Translate(0, 5);

        _lblCooldown = CreateText(body, 22, Color4f.White);
        _lblCooldown.Node!.Name = "SkillTooltipCooldown";
        _lblCooldown.Transform!.Translate(75, 70);

        _lblRange = CreateText(body, 22, Color4f.White);
        _lblRange.Node!.Name = "SkillTooltipRange";
        _lblRange.Transform!.Translate(-75, 70);

        _lblCost = CreateText(body, 22, Color4f.White);
        _lblCost.Node!.Name = "SkillTooltipCost";
        _lblCost.Transform!.Translate(0, -60);
    }

    public void Cleanup()
    {
        if (_root.Parent == null)
        {
            return;
        }

        _root.DetachFromParent();
    }

    public void Show(SkillConfig skill, Vector2 position)
    {
        float yShift = skill.CanBoost
            ? (HEIGHT_NAME_HEADER + HEIGHT_BODY + HEIGHT_BOOST_FOOTER) * 0.5f
            : HEIGHT_BODY * 0.5f;
        _root.Transform.SetPosition(position.X, position.Y + yShift);
        _root.IsEnabled = true;

        if (skill.Id == _lastSkillId)
        {
            return;
        }

        _lastSkillId = skill.Id;
        _lblName.Text = skill.Name;
        _lblDescription.Text = skill.Description;
        _lblCooldown.Text = $"Cooldown: {skill.Cooldown}";
        _lblRange.Text = $"Range: {skill.Range}";

        SetupCostText();

        if (skill.CanBoost)
        {
            SetupBoostFooter();
        }
        else if (_sprBoostFooter != null)
        {
            _sprBoostFooter.Node!.DetachFromParent();
            _sprBoostFooter = null;
            _lblBoostTooer = null;
        }

        return;

        void SetupCostText()
        {
            if (skill.APCost == 0
                && skill.TPCost == 0)
            {
                return;
            }

            string resourceStr = "[Cost: ";
            bool drewAny = false;

            if (skill.APCost > 0)
            {
                resourceStr += $"{skill.APCost} AP";
                drewAny = true;
            }

            if (skill.TPCost > 0)
            {
                if (drewAny)
                {
                    resourceStr += ", ";
                }

                resourceStr += $"{skill.TPCost} TP";
                drewAny = true;
            }

            if (skill.SelfRegen.TP > 0)
            {
                if (drewAny)
                {
                    resourceStr += "] [";
                }

                resourceStr += $"Regen: {skill.SelfRegen.TP} TP";
            }

            resourceStr += "]";
            _lblCost.Text = resourceStr;
        }

        void SetupBoostFooter()
        {
            if (_sprBoostFooter == null)
            {
                _sprBoostFooter = CreateSquare(_root, HEIGHT_BOOST_FOOTER, new Color4f(50, 50, 50, 245));
                _sprBoostFooter.Node!.Name = "SkillTooltipFooter";
                _sprBoostFooter.Transform!.Translate(0, -((HEIGHT_BODY + HEIGHT_BOOST_FOOTER) * 0.5f));

                _lblBoostTooer = CreateText(_sprBoostFooter.Node!, 22, Color4f.White);
                _lblBoostTooer.Node!.Name = "SkillTooltipBoostCost";
            }

            _lblBoostTooer!.Text = $"TP Cost to Boost: {skill.TPCostBoosted}";
        }
    }

    public void Hide()
    {
        _root.IsEnabled = false;
    }

    private TextComponent CreateText(SceneNode parent, int size, Color4f color, TextAlignment alignment = TextAlignment.Center)
    {
        return parent.CreateChildSceneNode("SkillTooltipText").AttachComponent(new TextComponent(
            font: Fonts.Default,
            text: "-",
            fontSize: size,
            color: color,
            alignment: alignment,
            zOrder: ZOrdering.UI_TOOLTIP + 5,
            usage: GpuUsage.Dynamic,
            renderMask: UICamera.MASK,
            componentName: "SkillTooltipLabel"));
    }

    private SpriteComponent CreateSquare(SceneNode parent, float height, Color4f color)
    {
        return parent.CreateChildSceneNode("SkillTooltipSquare").AttachComponent(new SpriteComponent(new SpriteSettings(
            new Material(BuiltinMaterials.UntexturedSingleColor),
            new Vector2(WIDTH, height))
        {
            RenderMask = UICamera.MASK,
            Color = color,
            ZOrder = ZOrdering.UI_TOOLTIP,
        }));
    }
}
