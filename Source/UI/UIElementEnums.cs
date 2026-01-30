
namespace RPG.UI;

public enum UIActionElementStates
{
    Idle,
    PrimaryPressed,
    SecondaryPressed,
    Hovered,
}

public enum UIElementActions
{
    Reset = 0,

    HoverStart,
    HoverEnd,
    PrimaryPressed,
    PrimaryHeld,
    PrimaryReleased,
    PrimaryCommitted,
    SecondaryPressed,
    SecondaryHeld,
    SecondaryReleased,
    SecondaryCommitted,
}
