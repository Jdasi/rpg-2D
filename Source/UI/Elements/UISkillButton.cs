using RPG.Audio;
using RPG.Skills;
using System.Diagnostics.CodeAnalysis;

namespace RPG.UI.Elements;

internal abstract class UISkillButton : UIActionElement
{
    public event Action? PrimaryAction;
    public event Action<bool>? HoveredAction;

    [NotNull]
    public SkillConfig? Skill { get; protected set; } = null;

    public abstract void SetHighlightEnabled(bool enabled);

    protected override void OnUIStateChanged(UIActionElementStates state)
    {
        switch (UIState)
        {
            case UIActionElementStates.Hovered:
            {
                HoveredAction?.Invoke(true);
            } break;

            case UIActionElementStates.Idle:
            {
                HoveredAction?.Invoke(false);
            } break;
        }
    }

    protected sealed override bool HandleUIAction(UIElementActions action)
    {
        switch (action)
        {
            case UIElementActions.HoverStart:
            {
                AudioClipManager.Play(UIAudioClips.Blik_0);
            } break;

            case UIElementActions.PrimaryPressed:
            {
                return true;
            }

            case UIElementActions.PrimaryCommitted:
            {
                if (Interactive)
                {
                    PrimaryAction?.Invoke();
                }

                return true;
            }
        }

        return false;
    }
}
