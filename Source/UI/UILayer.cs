using Aleya.Scene;
using RPG.Core;

namespace RPG.UI;

internal class UILayer
{
    public bool IsValid => _root != null;

    public bool IsEnabled
    {
        get => _root?.IsEnabled ?? false;
        set
        {
            if (_root == null)
            {
                return;
            }

            _root.IsEnabled = value;
        }
    }

    public uint Uid { get; }
    public bool KeepOnTop { get; }
    public SceneNode? Root => _root;
    public IReadOnlyList<UIElement>? Elements => _elements;

    private List<UIElement>? _elements;
    private SceneNode? _root;
    private int _baseZOrder;

    public UILayer(uint uid, bool keepOnTop, SceneNode root)
    {
        Uid = uid;
        KeepOnTop = keepOnTop;

        _root = root;
        _root.Transform.OnChanged += OnTransformChanged;

        if (_root.Parent != Application.SceneManager.Root)
        {
            _root.Parent!.Transform.OnChanged += OnTransformChanged;
        }

        return;

        void OnTransformChanged(object? sender, EventArgs e)
        {
            for (int i = 0; i < Elements?.Count; ++i)
            {
                Elements[i].RecalculateBounds();
            }
        }
    }

    public UIElement? GetElement(int index)
    {
        if (index < 0
            || _elements == null
            || _elements.Count <= index)
        {
            return null;
        }

        return _elements[index];
    }

    public void AddElement(UIElement element)
    {
        Log.Assert(_root != null, LogChannel.UILayer, "AddElement - _root was null");
        _elements ??= [];
        _elements.Add(element);
        _root.AttachChild(element);
        element.SetBaseZOrder(_baseZOrder);

        if (element is UIActionElement actionElement)
        {
            actionElement.ResetUIState();
        }
    }

    public void RemoveElement(UIElement element)
    {
        if (_elements == null)
        {
            return;
        }

        if (!_elements.Remove(element))
        {
            return;
        }

        element.DetachFromParent();

        if (_elements.Count == 0)
        {
            _elements = null;
        }
    }

    public void Clear()
    {
        if (_elements == null)
        {
            return;
        }

        foreach (var element in _elements)
        {
            element.DetachFromParent();
        }

        _elements = null;
    }

    public void UpdateBaseZOrder(int baseZOrder)
    {
        _baseZOrder = baseZOrder;

        if (_elements == null)
        {
            return;
        }

        for (int i = 0; i < _elements.Count; ++i)
        {
            _elements[i].SetBaseZOrder(_baseZOrder);
        }
    }

    public void Destroy()
    {
        if (_root == null)
        {
            return;
        }

        _root.DetachFromParent();
        _root = null;
    }
}
