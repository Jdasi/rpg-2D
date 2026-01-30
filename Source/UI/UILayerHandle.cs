using Aleya.Math;
using RPG.Core;
using System.Diagnostics;
using System.Numerics;

namespace RPG.UI;

internal class UILayerHandle
{
    public uint LayerUid => _layer.Uid;
    public Transform? Transform => _layer.Root?.Transform;

    private readonly UILayer _layer;
    private readonly IUILayerManagement _layerManagement;

    public UILayerHandle(UILayer layer, IUILayerManagement layerManagement)
    {
        _layer = layer;
        _layerManagement = layerManagement;
    }

    public void Destroy()
    {
        if (!_layer.IsValid)
        {
            return;
        }

        UIManager.DestroyLayer(this);
    }

    public bool IsActive()
    {
        AssertLayerValid();
        return _layer.IsEnabled;
    }

    public void SetActive(bool active, UILayerActivationFlags flags = UILayerActivationFlags.None)
    {
        AssertLayerValid();

        if (IsActive() == active)
        {
            return;
        }

        _layerManagement.SetLayerActive(_layer, active, flags);
    }

    public void BringToFront()
    {
        AssertLayerValid();
        _layerManagement.BringToFront(_layer);
    }

    public UIElement? GetElement(int index)
    {
        return _layer.GetElement(index);
    }

    public T AddElement<T>(T element) where T : UIElement
    {
        AssertLayerValid();
        _layer.AddElement(element);

        return element;
    }

    public void RemoveElement(UIElement element)
    {
        AssertLayerValid();
        _layer.RemoveElement(element);
    }

    public void Clear()
    {
        _layer.Clear();
    }

    public Vector2 GetPosition()
    {
        AssertLayerValid();
        return _layer.Root!.Transform.Translation2D;
    }

    public void SetPosition(Vector2 position)
    {
        AssertLayerValid();
        _layer.Root!.Transform.Translation2D = position;
    }

    public void SetPosition(float x, float y)
    {
        SetPosition(new Vector2(x, y));
    }

    [Conditional("DEBUG")]
    private void AssertLayerValid()
    {
        Log.Assert(_layer.IsValid, LogChannel.UILayerHandle, $"_layer was invalid");
    }
}
