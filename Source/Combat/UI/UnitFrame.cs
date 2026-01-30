using Aleya;
using Aleya.Gfx;
using Aleya.Resources;
using Aleya.Scene;
using Aleya.Scene.Components;
using RPG.Cameras;
using RPG.Characters;
using RPG.Core;
using RPG.UI.Nodes;
using System.Numerics;

namespace RPG.Combat.UI;

internal class UnitFrame : SceneNode
{
    public float Health => _slider.Value;

    private readonly Slider _slider;
    private readonly TextComponent _text;
    private readonly SpriteComponent _archetypeIcon;

    private int _health;
    private int _maxHealth;
    private bool _focused;

    public UnitFrame(int health, int maxHealth, CharacterArchetypes archetype)
        : base("UnitFrame")
    {
        _health = health;
        _maxHealth = maxHealth;

        Log.Assert(maxHealth > 0, LogChannel.UnitFrame, $"Ctor - maxHealth was <= 0");
        _slider = AttachChild(new Slider(new Vector2(70, 9), CalculateHealthPercent()));
        _slider.BackgroundColor = new Color4f(0, 0, 0);
        _slider.ForegroundColor = new Color4f(0.6f, 0, 0);
        _slider.Border = 2;

        var textRoot = CreateChildSceneNode("UnitFrame_Text");
        _text = textRoot.AttachComponent(new TextComponent(
            font: Fonts.Numbers,
            text: CalculateHealthString(),
            fontSize: 8,
            color: Color4f.White,
            alignment: TextAlignment.Center,
            zOrder: 0,
            usage: GpuUsage.Dynamic,
            renderMask: GameCamera.MASK));

        Atlas archetypeAtlas = new Atlas(new Vector2(512, 512), new Vector2(128, 128));
        var archetypeIconRoot = CreateChildSceneNode("UnitFrame_Icon");
        _archetypeIcon = archetypeIconRoot.AttachComponent(new SpriteComponent("Materials/CombatUI/Archetypes",
            archetypeAtlas.At((int)archetype), new Vector2(128, 128), 0));
        _archetypeIcon.Transform!.SetScale(0.25f);
        _archetypeIcon.Transform.Translate(-35, 0);

        RefreshZOrder();
    }

    public void RefreshHealth(int health)
    {
        _health = health;
        Refresh();
    }

    public void RefreshMaxHealth(int maxHealth)
    {
        _maxHealth = maxHealth;
        Refresh();
    }

    public void RefreshZOrder()
    {
        int zOrder = ZOrdering.Calculate(this, ZOrdering.GAME_BATTLER_HEALTH);

        if (_focused)
        {
            zOrder += ZOrdering.GAME_FOCUS_FADE;
        }

        _slider.ZOrder = zOrder;
        _text.ZOrder = _slider.ZOrder + 1;
        _archetypeIcon.ZOrder = _slider.ZOrder + 2;
    }

    public void SetFocused(bool focused)
    {
        _focused = focused;
        RefreshZOrder();
    }

    private float CalculateHealthPercent()
    {
        return _health / (float)_maxHealth;
    }

    private string CalculateHealthString()
    {
        return $"{_health} / {_maxHealth}";
    }

    private void Refresh()
    {
        _slider.Value = CalculateHealthPercent();
        _text.Text = CalculateHealthString();
    }
}
