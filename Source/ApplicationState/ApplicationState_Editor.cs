#if DEBUG
using Aleya;
using Aleya.Gfx;
using Aleya.Input;
using Aleya.Math;
using Aleya.Resources;
using Aleya.Scene;
using Aleya.Scene.Components;
using RPG.Cameras;
using RPG.Combat.UI;
using RPG.Combat.VisualMaps;
using RPG.Core;
using RPG.Core.StateManagement;
using RPG.Input;
using RPG.Input.PlayerControl;
using System.Numerics;

namespace RPG.ApplicationState;

internal class ApplicationState_Editor : FsmState, IPlayerControlHandler,
    FsmStateAspects.IOnEnter, FsmStateAspects.IOnExit, FsmStateAspects.IOnUpdate, FsmStateAspects.IFinishWithEvent
{
    public PlayerControlHandlerIds PlayerControlHandlerId => PlayerControlHandlerIds.Editor;
    public event FsmStateAspects.FinishHandler? Finished;

    private const int MAX_DIMENSION = 39;

    private readonly Dictionary<Vector2i, SpriteComponent> _tiles;
    private readonly SceneNode _root;
    private readonly GridCursor _cursor;
    private readonly Material _mapSystemMaterial;
    private readonly Atlas _mapSystemAtlas;
    private readonly Material _mapMaterial;
    private readonly Atlas _mapAtlas;
    private readonly Vector2[] _tileConvexHull;
    private readonly Area _area;

    private Vector2i? _coord;
    private bool _coordChanged;

    public ApplicationState_Editor()
    {
        _tiles = new Dictionary<Vector2i, SpriteComponent>(MAX_DIMENSION * MAX_DIMENSION);
        _root = BaseGame.SceneManager.CreateChildSceneNode("EditorRoot");
        _mapSystemMaterial = new Material("Materials/CombatUI/MapBattleTilesetSystem");
        _mapSystemAtlas = new Atlas(_mapSystemMaterial.GetTexture(0)!.Dimensions, VisualMap.TILE_SIZE);
        _cursor = _root.AttachChild(new GridCursor(_mapSystemMaterial, _mapSystemAtlas, ZOrdering.GAME_MAP_SYSTEM + 10));
        _cursor.Color = Color4b.White;
        _cursor.IsEnabled = false;
        _tileConvexHull = new Vector2[4];
        _area = new Area(0, 0, MAX_DIMENSION);

        _mapMaterial = new Material("Materials/CombatUI/MapBattleTilesetGrass");
        _mapAtlas = new Atlas(_mapMaterial.GetTexture(0)!.Dimensions, VisualMap.TILE_SIZE);
    }

    public void OnEnter()
    {
        PlayerControl.RegisterHandler(this);
        CenterCamera();
    }

    public void OnExit()
    {
        PlayerControl.UnregisterHandler(this);
        _root.DetachFromParent();
    }

    public void OnUpdate()
    {
        if (HandleSystemInput())
        {
            return;
        }

        if (_cursor.IsEnabled)
        {
            _cursor.Move(_coord!.Value.ToArea());
            HandleCursorInput();
        }

        _coordChanged = false;

        return;

        bool HandleSystemInput()
        {
            if (BaseGame.InputManager.IsKeyboardKeyPressed(Bindings.MENU))
            {
                Finished?.Invoke(ApplicationStateTriggers.GoToMenu);
                return true;
            }

            if (BaseGame.InputManager.IsKeyboardKeyPressed(Bindings.CENTER_CAMERA))
            {
                CenterCamera();
                return true;
            }

            return false;
        }

        void HandleCursorInput()
        {
            if (BaseGame.InputManager.IsMouseButtonPressed(MouseButton.Left)
                ||
                _coordChanged && BaseGame.InputManager.IsMouseButtonDown(MouseButton.Left))
            {
                CreateTile(_coord.Value, 0);
            }
            else if (BaseGame.InputManager.IsMouseButtonPressed(MouseButton.Right)
                ||
                _coordChanged && BaseGame.InputManager.IsMouseButtonDown(MouseButton.Right))
            {
                DestroyTile(_coord.Value);
            }
        }
    }

    public void GainedFocus()
    {
        _cursor.IsEnabled = true;
    }

    public void LostFocus()
    {
        _cursor.IsEnabled = false;
    }

    public bool HandlePlayerControl()
    {
        Vector2i coord = VisualMap.WorldToCoord(PlayerControl.LastMousePos);
        _coordChanged = _coord != coord;
        _coord = coord;

        if (!_area.Contains(coord))
        {
            return false;
        }

        if (_coordChanged)
        {
            var world = VisualMap.CoordToWorld(coord);
            _tileConvexHull[0] = new Vector2(world.X - VisualMap.TILE_SIZE_X_HALF, world.Y);
            _tileConvexHull[1] = new Vector2(world.X, world.Y + VisualMap.TILE_SIZE_Y_QUARTER);
            _tileConvexHull[2] = new Vector2(world.X + VisualMap.TILE_SIZE_X_HALF, world.Y);
            _tileConvexHull[3] = new Vector2(world.X, world.Y - VisualMap.TILE_SIZE_Y_QUARTER);
        }

        if (!ConvexHull.IsPointInside(_tileConvexHull, PlayerControl.LastMousePos))
        {
            return false;
        }

        return true;
    }

    private void CenterCamera()
    {
        GameCamera.SetPosition(VisualMap.CoordToWorld(_area.GetCenter()));
    }

    private void CreateTile(Vector2i coord, int atlasIndex)
    {
        DestroyTile(coord);

        var tileNode = _root.CreateChildSceneNode("MapTile");
        var pos = VisualMap.CoordToWorld(coord);
        var sprite = new SpriteComponent(
            _mapMaterial,
            _mapAtlas.At(atlasIndex),
            VisualMap.TILE_SIZE,
            ZOrdering.Calculate(pos.Y, ZOrdering.GAME_MAP_BASE));

        tileNode.AttachComponent(sprite);
        tileNode.Transform.SetPosition(pos);

        _tiles[coord] = sprite;
    }

    private void DestroyTile(Vector2i coord)
    {
        if (!_tiles.TryGetValue(coord, out var tile))
        {
            return;
        }

        tile.Node!.DetachFromParent();
        _tiles.Remove(coord);
    }
}
#endif