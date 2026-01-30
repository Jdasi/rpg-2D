using RPG.Cameras;
using RPG.UI;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;

namespace RPG.Input.PlayerControl;

internal class PlayerControl
{
    public static Vector2 LastMousePos { get; private set; }
    public static Vector2 LastUIMousePos { get; private set; }

    [NotNull]
    private static PlayerControl? _instance = null;

    private readonly UIManager _uiManager;

    private List<IPlayerControlHandler>? _controlHandlers;
    private IPlayerControlHandler? _lastControlHandler;

    public PlayerControl(UIManager uiManager)
    {
        _instance = this;
        _uiManager = uiManager;
    }

    public static void RegisterHandler(IPlayerControlHandler handler)
    {
        _instance._controlHandlers ??= [];
        _instance._controlHandlers.Add(handler);

        // new handlers start without focus
        handler.LostFocus();

        if (_instance._controlHandlers.Count > 1)
        {
            _instance._controlHandlers.Sort((a, b) => a.PlayerControlHandlerId.CompareTo(b.PlayerControlHandlerId));
        }
    }

    public static void UnregisterHandler(IPlayerControlHandler handler)
    {
        if (_instance._controlHandlers == null)
        {
            return;
        }

        if (_instance._lastControlHandler == handler)
        {
            _instance._lastControlHandler.LostFocus();
            _instance._lastControlHandler = null;
        }

        for (int i = 0; i < _instance._controlHandlers.Count; ++i)
        {
            if (_instance._controlHandlers[i].PlayerControlHandlerId != handler.PlayerControlHandlerId)
            {
                continue;
            }

            if (_instance._controlHandlers.Count == 1)
            {
                _instance._controlHandlers = null;
            }
            else
            {
                _instance._controlHandlers.RemoveAt(i);
            }

            break;
        }
    }

    public static bool HasFocus(IPlayerControlHandler handler)
    {
        return HasFocus(handler.PlayerControlHandlerId);
    }

    public static bool HasFocus(PlayerControlHandlerIds id)
    {
        return _instance._lastControlHandler?.PlayerControlHandlerId == id;
    }

    public void Update()
    {
        LastMousePos = GameCamera.GetWorldMousePosition();
        LastUIMousePos = UICamera.GetWorldMousePosition();

        if (_uiManager.HandleMouse())
        {
            if (_lastControlHandler != null)
            {
                _lastControlHandler.LostFocus();
                _lastControlHandler = null;
            }

            return;
        }

        if (_controlHandlers == null)
        {
            return;
        }

        for (int i = 0; i < _controlHandlers.Count; ++i)
        {
            var handler = _controlHandlers[i];

            if (!handler.HandlePlayerControl())
            {
                if (_lastControlHandler == handler)
                {
                    ClearCurrentPlayerControlHandler();
                }

                continue;
            }

            if (_lastControlHandler == null
                || handler.PlayerControlHandlerId < _lastControlHandler.PlayerControlHandlerId)
            {
                ClearCurrentPlayerControlHandler();
                _lastControlHandler = handler;
                _lastControlHandler.GainedFocus();
            }

            break;
        }

        return;

        void ClearCurrentPlayerControlHandler()
        {
            _lastControlHandler?.LostFocus();
            _lastControlHandler = null;
        }
    }
}
