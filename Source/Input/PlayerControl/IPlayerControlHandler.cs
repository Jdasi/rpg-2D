namespace RPG.Input.PlayerControl;

internal enum PlayerControlHandlerIds
{
    Dialogue,
    CombatUI,
    Editor,
}

internal interface IPlayerControlHandler
{
    PlayerControlHandlerIds PlayerControlHandlerId { get; }

    /// <summary>
    /// Called when <see cref="HandlePlayerControl"/> returns TRUE after previously returning FALSE.
    /// <see cref="PlayerControl"/> Will stop testing for other handlers.
    /// </summary>
    void GainedFocus();

    /// <summary>
    /// Called when <see cref="HandlePlayerControl"/> returns FALSE after previously returning TRUE.
    /// <see cref="PlayerControl"/> Will try to find a deeper handler.
    /// </summary>
    void LostFocus();

    /// <summary>
    /// Called when <see cref="PlayerControl"/> hasn't already been handled by something this frame.
    /// </summary>
    /// <returns>TRUE if player control was handled by this service, otherwise FALSE.</returns>
    bool HandlePlayerControl();
}
