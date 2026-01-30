using RPG.Core;
using System.Numerics;

namespace RPG.UI;

internal abstract class UIActionElement : UIElement
{
    [Flags]
    private enum InternalFlags
    {
        Hovered = Bits.Bit1,
        PrimaryPressed = Bits.Bit2,
        SecondaryPressed = Bits.Bit3,
    }

    /// <summary>
    /// The overall state of this UI Action Element.
    /// </summary>
    public UIActionElementStates UIState { get; private set; }

    /// <summary>
    ///  Whether the element can be interacted with. Default is true.
    /// </summary>
    public bool Interactive
    {
        get => _interactive;
        set
        {
            if (_interactive == value)
            {
                return;
            }

            _interactive = value;
            ResetUIState();
        }
    }

    private int _internalFlags;
    private bool _interactive;

    public void UIHoverStart()
    {
        if (Bit.IsFlagSet(_internalFlags, (int)InternalFlags.Hovered))
        {
            return;
        }

        Bit.SetFlag(ref _internalFlags, (int)InternalFlags.Hovered);
        RefreshUIState();
        HandleUIAction(UIElementActions.HoverStart);
    }

    public bool TestInteraction(Vector2 point, bool isPrimaryDown, bool prevPrimaryDown, bool isSecondaryDown, bool prevSecondaryDown)
    {
        bool prevHovered = Bit.IsFlagSet(_internalFlags, (int)InternalFlags.Hovered);
        bool hovered = ContainsPoint(point);

        if (hovered)
        {
            Bit.SetFlag(ref _internalFlags, (int)InternalFlags.Hovered);
        }
        else
        {
            Bit.ClearFlag(ref _internalFlags, (int)InternalFlags.Hovered);
        }

        UIElementActions action;

        // primary pressed
        if (isPrimaryDown && !prevPrimaryDown
            && !Bit.IsFlagSet(_internalFlags, (int)InternalFlags.SecondaryPressed))
        {
            Bit.SetFlag(ref _internalFlags, (int)InternalFlags.PrimaryPressed);
            action = UIElementActions.PrimaryPressed;
        }
        // primary held
        else if (isPrimaryDown && prevPrimaryDown
            && !Bit.IsFlagSet(_internalFlags, (int)InternalFlags.SecondaryPressed))
        {
            action = UIElementActions.PrimaryHeld;
        }
        // primary released
        else if (!isPrimaryDown && prevPrimaryDown
            && Bit.IsFlagSet(_internalFlags, (int)InternalFlags.PrimaryPressed)
            && !Bit.IsFlagSet(_internalFlags, (int)InternalFlags.SecondaryPressed))
        {
            Bit.ClearFlag(ref _internalFlags, (int)InternalFlags.PrimaryPressed);
            action = hovered ? UIElementActions.PrimaryCommitted : UIElementActions.PrimaryReleased;
        }
        // secondary pressed
        else if (isSecondaryDown && !prevSecondaryDown
            && !Bit.IsFlagSet(_internalFlags, (int)InternalFlags.PrimaryPressed))
        {
            Bit.SetFlag(ref _internalFlags, (int)InternalFlags.SecondaryPressed);
            action = UIElementActions.SecondaryPressed;
        }
        // secondary held
        else if (isSecondaryDown && prevSecondaryDown
            && !Bit.IsFlagSet(_internalFlags, (int)InternalFlags.PrimaryPressed))
        {
            action = UIElementActions.SecondaryHeld;
        }
        // secondary released
        else if (!isSecondaryDown && prevSecondaryDown
            && Bit.IsFlagSet(_internalFlags, (int)InternalFlags.SecondaryPressed)
            && !Bit.IsFlagSet(_internalFlags, (int)InternalFlags.PrimaryPressed))
        {
            Bit.ClearFlag(ref _internalFlags, (int)InternalFlags.SecondaryPressed);
            action = hovered ? UIElementActions.SecondaryCommitted : UIElementActions.SecondaryReleased;
        }
        // hover start
        else if (!prevHovered && hovered)
        {
            action = UIElementActions.HoverStart;
        }
        // hover end
        else if (prevHovered && !hovered)
        {
            action = UIElementActions.HoverEnd;
        }
        // nothing
        else
        {
            return false;
        }

        RefreshUIState();

        if (HandleUIAction(action))
        {
            return true;
        }
        else if (isSecondaryDown && !prevSecondaryDown
            && Bit.IsFlagSet(_internalFlags, (int)InternalFlags.SecondaryPressed))
        {
            // allow primary press if secondary press wasn't consumed
            Bit.ClearFlag(ref _internalFlags, (int)InternalFlags.SecondaryPressed);
        }

        return false;
    }

    public void ResetUIState()
    {
        UIState = UIActionElementStates.Idle;
        _internalFlags = 0;

        OnUIStateChanged(UIState);
        HandleUIAction(UIElementActions.Reset);
    }

    protected abstract void OnUIStateChanged(UIActionElementStates state);
    protected abstract bool HandleUIAction(UIElementActions action);

    private void RefreshUIState()
    {
        UIActionElementStates prevState = UIState;

        if (Bit.IsFlagSet(_internalFlags, (int)InternalFlags.PrimaryPressed))
        {
            UIState = UIActionElementStates.PrimaryPressed;
        }
        else if (Bit.IsFlagSet(_internalFlags, (int)InternalFlags.SecondaryPressed))
        {
            UIState = UIActionElementStates.SecondaryPressed;
        }
        else if (Bit.IsFlagSet(_internalFlags, (int)InternalFlags.Hovered))
        {
            UIState = UIActionElementStates.Hovered;
        }
        else
        {
            UIState = UIActionElementStates.Idle;
        }

        if (UIState != prevState)
        {
            OnUIStateChanged(UIState);
        }
    }
}
