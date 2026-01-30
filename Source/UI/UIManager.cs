using Aleya.Input;
using Aleya.Scene;
using RPG.Core;
using RPG.Input.PlayerControl;
using System.Diagnostics.CodeAnalysis;
using System.Numerics;

namespace RPG.UI;

internal class UIManager : IUILayerManagement
{
    public static bool HasFocus => _instance._prevHandledMouse;
    public static bool HasInteractFocus => _instance._currentFocusElement != null
        || _instance._currentHoverElement != null;

    [NotNull]
    private static UIManager? _instance = null;

    private List<UILayer>? _inactivelayers;
    private List<UILayer>? _activeLayers;
    private UIActionElement? _currentFocusElement;
    private UIActionElement? _currentHoverElement;

    private bool _isPrimaryDown;
    private bool _isSecondaryDown;
    private bool _prevHandledMouse;
    private uint _nextUid;

    public UIManager()
    {
        _instance = this;
    }

    public bool HandleMouse()
    {
        bool prevPrimaryDown = _isPrimaryDown;
        bool prevSecondaryDown = _isSecondaryDown;

        _isPrimaryDown = Application.InputManager.IsMouseButtonDown(MouseButton.Left);
        _isSecondaryDown = Application.InputManager.IsMouseButtonDown(MouseButton.Right);

        if (_currentFocusElement != null)
        {
            _currentFocusElement.TestInteraction(PlayerControl.LastUIMousePos, _isPrimaryDown, prevPrimaryDown, _isSecondaryDown, prevSecondaryDown);

            if (_currentFocusElement is { UIState: UIActionElementStates.Idle or UIActionElementStates.Hovered })
            {
                if (_currentFocusElement.UIState is UIActionElementStates.Hovered)
                {
                    _currentHoverElement = _currentFocusElement;
                }

                _currentFocusElement = null;
            }

            _prevHandledMouse = true;
            return true;
        }

        if (!TryGetElement(PlayerControl.LastUIMousePos, out var element, out var layer))
        {
            if (_currentHoverElement != null)
            {
                _currentHoverElement.ResetUIState();
                _currentHoverElement = null;
            }

            _prevHandledMouse = false;
            return false;
        }

        var actionElement = element as UIActionElement;

        if (actionElement != _currentHoverElement)
        {
            _currentHoverElement?.ResetUIState();
            _currentHoverElement = actionElement;
            _currentHoverElement?.UIHoverStart();
        }

        if (actionElement != null)
        {
            if (actionElement.TestInteraction(PlayerControl.LastUIMousePos, _isPrimaryDown, prevPrimaryDown, _isSecondaryDown, prevSecondaryDown)
                && layer.IsValid)
            {
                _currentFocusElement = actionElement;
                _currentHoverElement = null;
            }
        }

        _prevHandledMouse = true;
        return true;
    }

    public static UILayerHandle CreateLayer()
    {
        return _instance.CreateLayerInternal(UICreateLayerFlags.None);
    }

    public static UILayerHandle CreateLayer(UICreateLayerFlags flags)
    {
        return _instance.CreateLayerInternal(flags);
    }

    public static UILayerHandle CreateLayer(UICreateLayerFlags flags = UICreateLayerFlags.None, SceneNode? customParent = null)
    {
        return _instance.CreateLayerInternal(flags, customParent);
    }

    public static UILayerHandle CreateLayer(UICreateLayerFlags flags = UICreateLayerFlags.None, UILayerHandle? customParent = null)
    {
        SceneNode? parent = null;

        if (_instance.TryGetLayer(customParent, out var layer))
        {
            Log.Assert(layer.IsValid, LogChannel.UIManager, $"CreateLayer - attempted to attach to an invalid UILayerHandle");
            parent = layer.Root;
        }

        return _instance.CreateLayerInternal(flags, parent);
    }

    public static void DestroyLayer(UILayerHandle? handle)
    {
        _instance.DestroyLayerInternal(handle);
    }

    public void Update()
    {
        // update all active layer elements
    }

    public void SetLayerActive(UILayer layer, bool enabled, UILayerActivationFlags flags = UILayerActivationFlags.None)
    {
        layer.IsEnabled = enabled;

        if (enabled)
        {
            if (_inactivelayers != null
                && _inactivelayers.Remove(layer)
                && _inactivelayers.Count == 0)
            {
                _inactivelayers = null;
            }

            _activeLayers ??= [];

            if (_activeLayers.Count > 0
                && flags.HasFlag(UILayerActivationFlags.SendToBack))
            {
                _activeLayers.Insert(0, layer);
                RefreshAllLayerZOrder();
            }
            else
            {
                bool foundKeepOnTop = false;
                int insertIndex = 0;

                for (int i = 0; i < _activeLayers.Count; ++i)
                {
                    if (!foundKeepOnTop)
                    {
                        insertIndex = i;
                    }

                    if (_activeLayers[i].KeepOnTop)
                    {
                        UpdateLayerZOrder(_activeLayers[i], i + 1);
                        foundKeepOnTop = true;
                    }
                }

                if (!foundKeepOnTop)
                {
                    insertIndex = _activeLayers.Count;
                }

                UpdateLayerZOrder(layer, insertIndex);
                _activeLayers.Insert(insertIndex, layer);
            }
        }
        else
        {
            if (_activeLayers != null
                && _activeLayers.Remove(layer)
                && _activeLayers.Count == 0)
            {
                _activeLayers = null;
            }

            _inactivelayers ??= [];
            _inactivelayers.Add(layer);
        }

        _currentFocusElement?.ResetUIState();
        _currentFocusElement = null;

        HandleMouse();
    }

    public void BringToFront(UILayer layer)
    {
        if (!layer.IsEnabled)
        {
            return;
        }

        int lastIndex = _activeLayers!.Count - 1;

        if (_activeLayers[lastIndex].Uid == layer.Uid)
        {
            return;
        }

        _activeLayers.Remove(layer);
        _activeLayers.Add(layer);

        RefreshAllLayerZOrder();
    }

    private UILayerHandle CreateLayerInternal(UICreateLayerFlags flags, SceneNode? parent = null)
    {
        uint uid = _nextUid++;
        string name = $"UILayerRoot(uid:{uid})";

        SceneNode root = parent != null
            ? parent.CreateChildSceneNode(name)
            : Application.SceneManager.CreateChildSceneNode(name);

        var layer = new UILayer(uid, flags.HasFlag(UICreateLayerFlags.KeepOnTop), root);
        SetLayerActive(layer, !flags.HasFlag(UICreateLayerFlags.StartDisabled));

        return new UILayerHandle(layer, this);
    }

    private void DestroyLayerInternal(UILayerHandle? handle)
    {
        if (handle == null)
        {
            return;
        }

        uint layerUid = handle.LayerUid;
        bool isLayerEnabled = handle.IsActive();

        if (!isLayerEnabled)
        {
            if (_inactivelayers != null)
            {
                int inactiveIndex = _inactivelayers.FindIndex(elem => elem.Uid == layerUid);
                _inactivelayers[inactiveIndex].Destroy();
                _inactivelayers.RemoveAt(inactiveIndex);
            }

            return;
        }

        if (_activeLayers == null)
        {
            return;
        }

        _currentFocusElement = null;

        int activeIndex = _activeLayers.FindIndex(elem => elem.Uid == layerUid);
        _activeLayers[activeIndex].Destroy();
        _activeLayers.RemoveAt(activeIndex);

        if (_activeLayers.Count == 0)
        {
            _activeLayers = null;
            return;
        }

        HandleMouse();
    }

    private bool TryGetElement(Vector2 point,
        [NotNullWhen(returnValue: true)] out UIElement? element,
        [NotNullWhen(returnValue: true)] out UILayer? layer)
    {
        element = null;
        layer = null;

        if (_activeLayers != null)
        {
            for (int activeLayerIndex = _activeLayers.Count - 1; activeLayerIndex >= 0; --activeLayerIndex)
            {
                layer = _activeLayers[activeLayerIndex];

                if (layer.Elements == null)
                {
                    continue;
                }

                for (int elementIndex = layer.Elements.Count - 1; elementIndex >= 0; --elementIndex)
                {
                    element = layer.Elements[elementIndex];

                    if (!element.IsEnabled)
                    {
                        continue;
                    }

                    if (element.ContainsPoint(point))
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    private bool TryGetLayer(UILayerHandle? handle, [NotNullWhen(returnValue: true)] out UILayer? layer)
    {
        if (handle == null)
        {
            layer = null;
            return false;
        }

        layer = Get(handle.IsActive() ? _activeLayers : _inactivelayers, handle.LayerUid);
        return layer != null;

        UILayer? Get(List<UILayer>? list, uint uid)
        {
            if (list == null)
            {
                return null;
            }

            for (int i = 0; i < list.Count; ++i)
            {
                if (list[i].Uid == uid)
                {
                    return list[i];
                }
            }

            return null;
        }
    }

    private void RefreshAllLayerZOrder()
    {
        for (int i = 0; i < _activeLayers?.Count; ++i)
        {
            UpdateLayerZOrder(_activeLayers[i], i);
        }
    }

    private void UpdateLayerZOrder(UILayer layer, int index)
    {
        layer.UpdateBaseZOrder(ZOrdering.UI_BASE + index * 100);
    }
}
