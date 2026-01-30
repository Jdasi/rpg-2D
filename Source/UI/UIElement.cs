using Aleya.Scene;
using System.Numerics;

namespace RPG.UI;

internal abstract class UIElement : SceneNode
{
    /// <summary> ZOrder of this element relative to its layer. </summary>
    public int RelativeZOrder
    {
        set
        {
            if (_relativeZOrder == value)
            {
                return;
            }

            _relativeZOrder = value;

            if (Parent != null)
            {
                SetBaseZOrder(_baseZOrder);
            }
        }
    }

    private int _baseZOrder;
    private int _relativeZOrder;

    public UIElement()
        : base("UIElement")
    {
        Transform.OnChanged += OnTransformChanged;
    }

    public void SetBaseZOrder(int zOrder)
    {
        _baseZOrder = zOrder;
        OnZOrderChanged(zOrder + _relativeZOrder);
    }

    public abstract bool ContainsPoint(Vector2 point);
    public abstract void RecalculateBounds();

    protected abstract void OnZOrderChanged(int zOrder);

    private void OnTransformChanged(object? sender, EventArgs e)
    {
        RecalculateBounds();
    }
}
