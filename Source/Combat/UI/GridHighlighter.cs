using Aleya;
using Aleya.Gfx;
using Aleya.Math;
using Aleya.Resources;
using Aleya.Scene;
using Aleya.Scene.Components;
using RPG.Combat.AI;
using RPG.Combat.VisualMaps;
using RPG.Core;

namespace RPG.Combat.UI;

internal class GridHighlighter
{
    private readonly NavGrid _grid;
    private readonly Material _mapSystemMaterial;
    private readonly Atlas _mapSystemAtlas;
    private readonly SceneNode _root;

    public GridHighlighter(NavGrid grid, Material mapSystemMaterial, Atlas mapSystemAtlas)
    {
        _grid = grid;
        _root = Application.SceneManager.CreateChildSceneNode("Highlights");
        _mapSystemMaterial = mapSystemMaterial;
        _mapSystemAtlas = mapSystemAtlas;

        var spriteSettings = new SpriteSettings(
            _mapSystemMaterial,
            VisualMap.TILE_SIZE)
        {
            Usage = GpuUsage.Dynamic,
        };

        int numTiles = grid.Size.X * grid.Size.Y;
        for (int i = 0; i < numTiles; ++i)
        {
            var coord = Helpers.IndexToCoord(i, grid.Size.X);
            var pos = VisualMap.CoordToWorld(coord);

            var sprite = new SpriteComponent(spriteSettings)
            {
                ZOrder = ZOrdering.Calculate(pos.Y, ZOrdering.GAME_MAP_SYSTEM),
            };

            var highlight = _root.CreateChildSceneNode("TileHighlight");
            highlight.AttachComponent(sprite);
            highlight.Transform.SetPosition(pos);

            SetHighlight(sprite, null, _mapSystemAtlas);
        }
    }

    public void Cleanup()
    {
        _root.DetachFromParent();
    }

    public void Clear()
    {
        for (int i = 0; i < _root.Children.Count; ++i)
        {
            SetHighlight(_root.Children[i].Components[0], null, _mapSystemAtlas);
        }
    }

    public void Clear(IEnumerable<Vector2i> coords)
    {
        foreach (var coord in coords)
        {
            Log.Assert(Helpers.IsCoordValid(coord, _grid.Size), LogChannel.GridTargetingHelper, $"Clear - coord is invalid: {coord}");
            SetHighlight(_root.Children[Helpers.CoordToIndex(coord, _grid.Size.X)].Components[0], null, _mapSystemAtlas);
        }
    }

    public void Highlight(Vector2i coord, Color4f color)
    {
        Log.Assert(Helpers.IsCoordValid(coord, _grid.Size), LogChannel.GridTargetingHelper, $"Highlight - coord is invalid: {coord}");
        SetHighlight(_root.Children[Helpers.CoordToIndex(coord, _grid.Size.X)].Components[0], color, _mapSystemAtlas);
    }

    public void Highlight(Area area, Color4f color)
    {
        foreach (var coord in area)
        {
            Highlight(coord, color);
        }
    }

    public void Highlight(IReadOnlyList<Area>? areas, Color4f color)
    {
        if (areas == null)
        {
            return;
        }

        for (int i = 0; i < areas.Count; ++i)
        {
            Highlight(areas[i], color);
        }
    }

    private void SetHighlight(Component component, Color4f? color, Atlas atlas)
    {
        var sprite = component as SpriteComponent;
        Log.Assert(sprite != null, LogChannel.GridTargetingHelper, "SetHighlight - component was not SpriteComponent");

        if (color != null)
        {
            sprite.Color = color.Value;
            sprite.AtlasRegion = atlas.At(2);
        }
        else
        {
            sprite.Color = new Color4f(25, 25, 25, 50);
            sprite.AtlasRegion = atlas.At(21);
        }
    }
}
