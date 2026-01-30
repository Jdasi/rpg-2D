using Aleya;
using Aleya.Gfx;
using Aleya.Resources;
using Aleya.Scene;
using Aleya.Scene.Components;
using RPG.Combat.AI;
using RPG.Combat.Participants;
using RPG.Combat.VisualMaps;
using RPG.Core;
using System.Numerics;

namespace RPG.Combat.UI;

internal class FakeVisualBattler
{
    public event Action<int>? PathLengthRefreshed;

    public int LastPathLength
    {
        get => _lastPathLength;
        set
        {
            _lastPathLength = value;
            PathLengthRefreshed?.Invoke(value);
        }
    }

    public readonly RequestTracker EnableRequests;

    private readonly CombatParticipant _participant;
    private readonly NavGrid _grid;
    private readonly Atlas _mapSystemAtlas;
    private readonly SceneNode _root;
    private readonly SceneNode _battlerRoot;
    private readonly SceneNode _visualPathRoot;
    private readonly VisualBattler _fakeBattler;
    private readonly SpriteSettings _pathSpriteSettings;

    private int _lastPathLength;

    public FakeVisualBattler(CombatParticipant participant, NavGrid grid, Material mapSystemMaterial, Atlas mapSystemAtlas)
    {
        _participant = participant;
        _grid = grid;
        _mapSystemAtlas = mapSystemAtlas;

        _root = Application.SceneManager.CreateChildSceneNode("FakeVisualBattler");
        _battlerRoot = _root.CreateChildSceneNode("Battler");
        _visualPathRoot = _root.CreateChildSceneNode("VisualPath");
        _pathSpriteSettings = new SpriteSettings(mapSystemMaterial, VisualMap.TILE_SIZE)
        {
            Usage = GpuUsage.Dynamic,
        };

        _fakeBattler = _battlerRoot.AttachChild(new VisualBattler(
            participant.Battler.Config,
            participant.Battler.Facing,
            () => true));

        _root.IsEnabled = false;
        _battlerRoot.IsEnabled = false;
        _visualPathRoot.IsEnabled = false;

        EnableRequests = new();
        EnableRequests.Toggled += VisibilityToggled;

        return;

        void VisibilityToggled()
        {
            _root.IsEnabled = EnableRequests.Any;

            if (!EnableRequests.Any)
            {
                ClearLastMove();
            }
        }
    }

    public void Cleanup()
    {
        _root.DetachFromParent();
    }

    public void Update()
    {
        _fakeBattler.Update();
    }

    public void Move(Area area, int arrivalDist)
    {
        var path = _grid.FindPath(_participant.Area, area, arrivalDist);
        LastPathLength = path != null ? path.Length - 1 : 0;

        _battlerRoot.IsEnabled = path != null;
        _visualPathRoot.IsEnabled = path != null;

        if (path == null)
        {
            return;
        }

        ShowVisualPath(path);
        MoveBattler(path, area);
    }

    public void ClearLastMove()
    {
        LastPathLength = 0;
        _battlerRoot.IsEnabled = false;
        _visualPathRoot.IsEnabled = false;
    }

    public void SetFacing(Directions facing)
    {
        _fakeBattler.SetFacing(facing);
    }

    public void SetColor(Color4f color)
    {
        _fakeBattler.Sprite.Color = color;
    }

    private void ShowVisualPath(Area[] path)
    {
        int remainingMovement = _participant.Movement;
        int highestIndex = 0;
        int offset = 0;

        for (int i = 0; i < path.Length; ++i)
        {
            Directions dirFromPrev = i - 1 >= 0
                ? path[i - 1].BottomLeft.CalculateFacing(path[i].BottomLeft)
                : Directions.None;

            Directions dirToNext = i + 1 < path.Length
                ? path[i].BottomLeft.CalculateFacing(path[i + 1].BottomLeft)
                : Directions.None;

            var pos = VisualMap.AreaToWorld(path[i]);

            if (i == remainingMovement)
            {
                _pathSpriteSettings.AtlasRegion = _mapSystemAtlas.At(CalculatePathAtlasRegionIndex(dirFromPrev, Directions.None));
                _pathSpriteSettings.Color = Color4f.White;
                _pathSpriteSettings.ZOrder = ZOrdering.Calculate(pos.Y, ZOrdering.GAME_MAP_SYSTEM + 10);
                UpdateOrCreatePathSprite(i, pos);

                ++highestIndex;
                offset = 1;
            }

            _pathSpriteSettings.AtlasRegion = _mapSystemAtlas.At(CalculatePathAtlasRegionIndex(dirFromPrev, dirToNext));
            _pathSpriteSettings.Color = i < remainingMovement ? Color4f.White : Color4f.Red;
            _pathSpriteSettings.ZOrder = ZOrdering.Calculate(pos.Y, ZOrdering.GAME_MAP_SYSTEM + 9);
            UpdateOrCreatePathSprite(i + offset, pos);

            ++highestIndex;
        }

        for (int i = highestIndex; i < _visualPathRoot.Children.Count; ++i)
        {
            _visualPathRoot.Children[i].IsEnabled = false;
        }

        return;

        int CalculatePathAtlasRegionIndex(Directions dirFromPrev, Directions dirToNext)
        {
            switch (dirFromPrev)
            {
                case Directions.Up:
                {
                    return dirToNext switch
                    {
                        Directions.Up => 7,
                        Directions.Left => 12,
                        Directions.Right => 11,
                        _ => 5,
                    };
                }

                case Directions.Down:
                {
                    return dirToNext switch
                    {
                        Directions.Down => 7,
                        Directions.Left => 9,
                        Directions.Right => 10,
                        _ => 3,
                    };
                }

                case Directions.Left:
                {
                    return dirToNext switch
                    {
                        Directions.Up => 10,
                        Directions.Down => 11,
                        Directions.Left => 8,
                        _ => 4,
                    };
                }

                case Directions.Right:
                {
                    return dirToNext switch
                    {
                        Directions.Up => 9,
                        Directions.Down => 12,
                        Directions.Right => 8,
                        _ => 6,
                    };
                }

                case Directions.None:
                {
                    return dirToNext switch
                    {
                        Directions.Up => 3,
                        Directions.Down => 5,
                        Directions.Left => 6,
                        Directions.Right => 4,
                        _ => 0,
                    };
                }

                default: return 0;
            }
        }

        void UpdateOrCreatePathSprite(int index, Vector2 pos)
        {
            SceneNode node;

            if (index >= _visualPathRoot.Children.Count)
            {
                node = _visualPathRoot.CreateChildSceneNode("PathElem");
                node.AttachComponent(new SpriteComponent(_pathSpriteSettings));
            }
            else
            {
                node = _visualPathRoot.Children[index];
                node.IsEnabled = true;
                var sprite = (SpriteComponent)node.Components[0];

                sprite.AtlasRegion = _pathSpriteSettings.AtlasRegion;
                sprite.Color = _pathSpriteSettings.Color;
                sprite.ZOrder = _pathSpriteSettings.ZOrder;
            }

            node.Transform.SetPosition(pos);
        }
    }

    private void MoveBattler(Area[] path, Area targetArea)
    {
        Area lastPathArea = path[^1];
        Directions facing;

        int remainingMovement = _participant.Movement;
        bool beyondMaxSpeed = LastPathLength > remainingMovement;

        if (!targetArea.Contains(lastPathArea))
        {
            facing = lastPathArea.CalculateFacing(targetArea);
        }
        /* TODO - a setting could re-enable this (sticks the fake battler to the end of the last allowed move)
        else if (beyondMaxSpeed)
        {
            lastPathArea = path[selectedParticipantSpeed];
            facing = lastPathArea.BottomLeft.CalculateFacing(path[selectedParticipantSpeed + 1].BottomLeft);
        }
        */
        else if (LastPathLength > 0)
        {
            facing = path[^2].BottomLeft.CalculateFacing(path[^1].BottomLeft);
        }
        else
        {
            return;
        }

        _fakeBattler.Transform!.SetPosition(VisualMap.AreaToWorld(lastPathArea));
        _fakeBattler.RefreshZOrder();

        SetColor(new Color4f(1, beyondMaxSpeed ? 0.2f : 1, beyondMaxSpeed ? 0.2f : 1, 0.7f));
        SetFacing(facing);
    }
}
