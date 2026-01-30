using Aleya;
using RPG.Combat.UI;
using RPG.Core;

namespace RPG.Skills;

internal class SkillEffectResult
{
    public LifeEffectIds LifeEffectId { get; init; }
    public int Value { get; init; }
    public int PrevHealth { get; init; }
    public int NewHealth { get; init; }
    public bool WasDodged { get; init; }
    public bool WasBlocked { get; init; }
    public bool WasCrit { get; init; }
    public Directions SourceDirection { get; init; }
    public Directions SlideDirection { get; init; }
    public Area SlideArea { get; init; }

    public TextPopupInfo? ToPopupInfo()
    {
        if (WasDodged)
        {
            return new TextPopupInfo()
            {
                Text = "Dodged",
                Color = new Color4f(0.95f, 0.95f, 0.95f),
            };
        }

        if (LifeEffectId is LifeEffectIds.Invalid)
        {
            return null;
        }

        string str = Value.ToString();
        Color4f color;

        if (LifeEffectId is LifeEffectIds.Damage)
        {
            color = WasCrit
                ? WasBlocked ? new Color4f(0.9f, 0.9f, 0.2f) : new Color4f(1f, 1f, 0.2f)
                : WasBlocked ? new Color4f(0.9f, 0.2f, 0.2f) : Color4f.White;

            if (WasBlocked)
            {
                str += " (Blocked)";
            }
        }
        else
        {
            color = Color4f.Green;
        }

        var baseInfo = new TextPopupInfo()
        {
            Text = str,
            Color = color,
            Priority = TextPopupPriorities.Damage,
        };

        return baseInfo;
    }
}
