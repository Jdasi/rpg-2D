using Aleya.Math;
using Aleya.Scene;
using Aleya.Scene.Components;
using RPG.Cameras;
using RPG.Combat.AI;
using RPG.Core;
using RPG.Input.PlayerControl;
using System.Numerics;

namespace RPG.Combat.VisualMaps;

internal class VisualMap : SceneNode
{
    public static readonly Vector2 TILE_SIZE = new(TILE_SIZE_X, TILE_SIZE_Y);

    public const float TILE_SIZE_X = 64;
    public const float TILE_SIZE_X_HALF = TILE_SIZE_X * 0.5f;
    public const float TILE_SIZE_X_QUARTER = TILE_SIZE_X * 0.25f;

    public const float TILE_SIZE_Y = 64;
    public const float TILE_SIZE_Y_HALF = TILE_SIZE_Y * 0.5f;
    public const float TILE_SIZE_Y_QUARTER = TILE_SIZE_Y * 0.25f;

    public readonly Vector2 Center;

    private readonly VisualMapConfig _visualMapConfig;

    public VisualMap(VisualMapConfig config, NavGrid grid)
        : base("VisualMap")
    {
        _visualMapConfig = config;
        InitBackdrop();

        Center = CoordToWorld(grid.Size / 2);
        GameCamera.SetPanBounds(Center,
            -_visualMapConfig.PanLimitX,
            _visualMapConfig.PanLimitX,
            -_visualMapConfig.PanLimitY * 0.66f,
            _visualMapConfig.PanLimitY);
    }

    public static Vector2i WorldToCoord(Vector2 worldPosition)
    {
        float x = worldPosition.X / TILE_SIZE_X_HALF;
        float y = (worldPosition.Y + TILE_SIZE_Y_QUARTER) / TILE_SIZE_Y_QUARTER;

        int col = (int)Helpers.RoundDown((x + y) / 2);
        int row = (int)Helpers.RoundDown(-((x - y) / 2));

        return new Vector2i(col, row);
    }

    public static Vector2 CoordToWorld(Vector2i coord)
    {
        return CoordToWorld(coord.X, coord.Y);
    }

    public static Vector2 CoordToWorld(int x, int y)
    {
        float worldX = (x - y) * TILE_SIZE_X_HALF;
        float worldY = (y + x) * TILE_SIZE_Y_QUARTER;

        return new Vector2(worldX, worldY);
    }

    public static Area CoordToWorldArea(Vector2i coord, int size)
    {
        int halfSize = (int)Math.Round(size * 0.5f);

        // centered on a tile
        if (size % 2 == 0)
        {
            return new Area(coord.X - halfSize, coord.Y - halfSize, size);
        }
        // between tile margins
        else
        {
            Vector2 world = CoordToWorld(coord);
            Vector2 diff = PlayerControl.LastMousePos - world;

            // offset left/right
            if (Math.Abs(diff.X) >= Math.Abs(diff.Y) * 2f)
            {
                world.X += TILE_SIZE_X_HALF * (diff.X >= 0 ? 1 : -1);
            }
            // offset up/down
            else
            {
                world.Y += TILE_SIZE_Y_QUARTER * (diff.Y >= 0 ? 1 : -1);
            }

            var newCoord = WorldToCoord(world - new Vector2(0, TILE_SIZE_Y_QUARTER * size));
            return new Area(newCoord, size);
        }
    }

    public static Vector2 AreaToWorld(Area area)
    {
        Vector2 bottomLeft = CoordToWorld(area.BottomLeft);
        Vector2 topRight = CoordToWorld(area.TopRight);

        return (bottomLeft + topRight) / 2;
    }

    public static Vector2 WorldDirection(Directions direction)
    {
        var diff = direction switch
        {
            Directions.Up => new Vector2(-TILE_SIZE_X_HALF, TILE_SIZE_Y_QUARTER),
            Directions.Down => new Vector2(TILE_SIZE_X_HALF, -TILE_SIZE_Y_QUARTER),
            Directions.Left => new Vector2(-TILE_SIZE_X_HALF, -TILE_SIZE_Y_QUARTER),
            Directions.Right => new Vector2(TILE_SIZE_X_HALF, TILE_SIZE_Y_QUARTER),
            _ => default,
        };

        return diff.Normalized();
    }

    private void InitBackdrop()
    {
        var node = CreateChildSceneNode("MapBackdrop");
        node.AttachComponent(new SpriteComponent(
            $"Materials/Scenarios/{_visualMapConfig.Material}",
            null,
            null,
            ZOrdering.GAME_MAP_BASE));
        node.Transform.SetScale(_visualMapConfig.Scale);
        node.Transform.Translate(_visualMapConfig.FudgeX, _visualMapConfig.FudgeY);
    }
}
