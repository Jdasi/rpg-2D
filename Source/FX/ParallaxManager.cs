using Aleya.Scene.Components;
using RPG.Cameras;
using RPG.Core;
using RPG.GlobalEvents;
using System.Numerics;

namespace RPG.FX;

public enum ParallaxHandle
{
    Invalid = 0,
}

public enum ParallaxModes
{
    Near,
    Far,
}

internal class ParallaxManager
{
    private readonly struct Item
    {
        public readonly ParallaxHandle Handle;
        public readonly SpriteComponent Sprite;
        public readonly Vector2 Factor;

        public Item(ParallaxHandle handle, SpriteComponent sprite, Vector2 factor)
        {
            Handle = handle;
            Sprite = sprite;
            Factor = factor;
        }

        public void Detach()
        {
            Sprite.Node!.DetachFromParent();
        }
    }

    public const ParallaxHandle INVALID_HANDLE = ParallaxHandle.Invalid;

    private readonly List<Item> _items;

    private ParallaxHandle _nextHandle;

    public ParallaxManager()
    {
        _items = [];

        Events.GameCameraMoved.ParallaxManager = this;
    }

    public void Cleanup()
    {
        for (int i = 0; i < _items.Count; ++i)
        {
            _items[i].Detach();
        }

        _items.Clear();

        Events.GameCameraMoved.ParallaxManager = null;
    }

    public ParallaxHandle Add(string path, Vector2 position, ParallaxModes mode, float scale = 1)
    {
        var factor = mode == ParallaxModes.Near ? new Vector2(1.3f, 1.17f) : new Vector2(0.02f, 0.01f);
        var sprite = GameCamera.CreateChild("ParallaxItem").AttachComponent(new SpriteComponent($"Materials/Parallax/{path}", null));
        sprite.ZOrder = mode == ParallaxModes.Near ? ZOrdering.GAME_PARALLAX_NEAR : ZOrdering.GAME_PARALLAX_FAR;
        sprite.Transform!.SetPosition(position - GameCamera.GetPosition() * factor);

        if (scale != 1)
        {
            sprite.Transform!.SetScale(scale);
        }

        var handle = ++_nextHandle;
        _items.Add(new Item(handle, sprite, factor));

        return handle;
    }

    public void Remove(ref ParallaxHandle handle)
    {
        if (handle == INVALID_HANDLE)
        {
            return;
        }

        for (int i = 0; i < _items.Count; ++i)
        {
            if (_items[i].Handle != handle)
            {
                continue;
            }

            _items[i].Detach();
            _items.RemoveAt(i);

            break;
        }

        handle = INVALID_HANDLE;
    }

    internal void OnGameCameraMoved(Vector2 from, Vector2 to)
    {
        Vector2 diff = to - from;

        for (int i = 0; i < _items.Count; ++i)
        {
            Item item = _items[i];
            Vector2 newPosition = item.Sprite.Transform!.Translation2D - diff * item.Factor;
            item.Sprite.Transform!.SetPosition(newPosition);
        }
    }
}
