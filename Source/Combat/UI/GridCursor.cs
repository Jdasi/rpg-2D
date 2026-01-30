using Aleya;
using Aleya.Gfx;
using Aleya.Math;
using Aleya.Resources;
using Aleya.Scene;
using Aleya.Scene.Components;
using RPG.Combat.VisualMaps;
using RPG.Core;

namespace RPG.Combat.UI;

internal class GridCursor : SceneNode
{
    private enum PieceIds
    {
        Whole,
        TopLeft,
        TopRight,
        BottomLeft,
        BottomRight,
        Top,
        Bottom,
        Left,
        Right,
    }

    public Area? Area => _lastArea;

    public Color4b Color
    {
        get => _lastColor;
        set
        {
            if (_lastColor == value)
            {
                return;
            }

            _lastColor = value;
            var color = new Color4f(value);

            for (int i = 0; i < _sprites.Count; ++i)
            {
                _sprites[i].Color = color;
            }
        }
    }

    public int RelativeZOrder
    {
        get => _relativeZOrder;
        set
        {
            if (_relativeZOrder == value)
            {
                return;
            }

            _relativeZOrder = value;
            RefreshZOrder();
        }
    }

    private readonly Material _material;
    private readonly Atlas _atlas;
    private readonly List<SpriteComponent> _sprites;

    private Area? _lastArea;
    private Color4b _lastColor;
    private int _relativeZOrder;

    public GridCursor(Material material, Atlas atlas, int relativeZOrder = 0)
        : base("GridCursor")
    {
        _material = material;
        _atlas = atlas;
        _sprites = [];
        _relativeZOrder = relativeZOrder;
    }

    public void Move(Area area)
    {
        if (_lastArea == area)
        {
            return;
        }

        int prevWidth = _lastArea?.GetWidth() ?? -1;
        int newWidth = area.GetWidth();
        _lastArea = area;

        var areaToWorld = VisualMap.AreaToWorld(area);
        Transform.SetPosition(areaToWorld);

        if (prevWidth != newWidth)
        {
            RefreshSpritesForArea(area, newWidth);
        }

        RefreshZOrder();
    }

    public void RefreshZOrder()
    {
        for (int i = 0; i < _sprites.Count; ++i)
        {
            _sprites[i].ZOrder = ZOrdering.Calculate(_sprites[i], _relativeZOrder);
        }
    }

    private void RefreshSpritesForArea(Area area, int width)
    {
        _sprites.Clear();
        DetachAllChildren();

        if (width == 0)
        {
            AttachPiece(area.BottomLeft, PieceIds.Whole);
            return;
        }

        // corner pieces
        AttachPiece(area.GetTopLeft(), PieceIds.TopLeft);
        AttachPiece(area.TopRight, PieceIds.TopRight);
        AttachPiece(area.BottomLeft, PieceIds.BottomLeft);
        AttachPiece(area.GetBottomRight(), PieceIds.BottomRight);

        if (width <= 1)
        {
            return;
        }

        // middle pieces
        for (int i = 1; i < width; ++i)
        {
            AttachPiece(area.TopRight.Project(Directions.Left, i), PieceIds.Top);
            AttachPiece(area.TopRight.Project(Directions.Down, i), PieceIds.Right);
            AttachPiece(area.BottomLeft.Project(Directions.Right, i), PieceIds.Bottom);
            AttachPiece(area.BottomLeft.Project(Directions.Up, i), PieceIds.Left);
        }
    }

    private void AttachPiece(Vector2i coord, PieceIds id)
    {
        var spriteRoot = BaseGame.SceneManager.CreateChildSceneNode($"CombatUICursor_{id}");
        spriteRoot.Transform.SetPosition(VisualMap.CoordToWorld(coord));
        AttachChild(spriteRoot, TransformReattachMode.KeepWorld);

        var sprite = new SpriteComponent(new SpriteSettings(_material, VisualMap.TILE_SIZE, _relativeZOrder)
        {
            AtlasRegion = _atlas.At(PieceIdToAtlasIndex(id)),
            Color = new Color4f(_lastColor),
            Usage = GpuUsage.Dynamic,
        });

        spriteRoot.AttachComponent(sprite);
        _sprites.Add(sprite);
    }

    private static int PieceIdToAtlasIndex(PieceIds id)
    {
        return id switch
        {
            PieceIds.Whole => 1,
            PieceIds.TopLeft => 13,
            PieceIds.TopRight => 14,
            PieceIds.BottomLeft => 16,
            PieceIds.BottomRight => 15,
            PieceIds.Top => 17,
            PieceIds.Bottom => 19,
            PieceIds.Left => 20,
            PieceIds.Right => 18,

            _ => default,
        };
    }
}
