using Aleya;
using Aleya.Math;
using RPG.Combat.AI;
using RPG.Combat.Participants;
using RPG.Combat.Runner;
using RPG.Combat.VisualMaps;
using RPG.Core;
using RPG.Input.PlayerControl;
using RPG.Skills;
using System.Numerics;

namespace RPG.Combat.UI;

internal class GridTargetingHelper
{
    private enum HighlightTypes
    {
        Valid,
        Invalid,
        Faded,
        Clear,
    }

    private readonly SkillConfig _skill;
    private readonly CombatRunner _runner;
    private readonly CombatParticipant _participant;
    private readonly NavGrid _grid;
    private readonly GridHighlighter _highlighter;
    private readonly FakeVisualBattler _fakeBattler;

    private readonly Color4f _highlightValidColor = new Color4f(1, 1, 0.5f, 0.8f);
    private readonly Color4f _highlightInvalidColor = new Color4f(1, 0.5f, 0.5f, 0.8f);
    private readonly Color4f _fadedColor = new Color4f(1, 1, 0.5f, 0.4f);
    private readonly List<GridTargetingOption> _options = [];

    private Vector2? _lastMousePos;
    private GridTargetingOption? _lastHighlightOption;
    private bool _canHighlight;

    public GridTargetingHelper(
        SkillConfig skill,
        CombatRunner runner,
        CombatParticipant participant,
        NavGrid grid,
        GridHighlighter highlighter,
        FakeVisualBattler fakeBattler)
    {
        _skill = skill;
        _runner = runner;
        _participant = participant;
        _grid = grid;
        _highlighter = highlighter;
        _fakeBattler = fakeBattler;

        Refresh(true);
    }

    public void Cleanup()
    {
        _fakeBattler.EnableRequests.Remove(TrackedRequestSources.CombatUI_GridTargetingHelper);
    }

    public bool HasValidOption()
    {
        if (!_canHighlight)
        {
            return false;
        }

        return _skill.Scope switch
        {
            SkillScopes.Self => true,
            SkillScopes.Area => _options[0].Coords.Count > 0,

            _ => _lastHighlightOption != null,
        };
    }

    public GridTargetingResult GetResult()
    {
        Directions direction = _skill.Scope switch
        {
            SkillScopes.Area => _options[0].Direction,

            _ => _lastHighlightOption?.Direction ?? Directions.None,
        };

        return new GridTargetingResult(direction, _options);
    }

    public void SetHighlightingEnabled(bool enabled)
    {
        _canHighlight = enabled;

        if (!_canHighlight)
        {
            _lastMousePos = null;
            Refresh(false);
        }
    }

    public void Update()
    {
        if (!MouseMovedEnough())
        {
            return;
        }

        _lastMousePos = PlayerControl.LastMousePos;
        Refresh(false);

        return;

        bool MouseMovedEnough()
        {
            if (_lastMousePos == null)
            {
                return true;
            }

            return Vector2.DistanceSquared(PlayerControl.LastMousePos, _lastMousePos.Value) > 3;
        }
    }

    private void Refresh(bool init)
    {
        switch (_skill.Scope)
        {
            case SkillScopes.Self:
            {
                if (init)
                {
                    _options.Add(GenerateSelfOption(_skill));
                    SetOptionHighlighted(_options[0], HighlightTypes.Faded);
                }
                else if (_canHighlight)
                {
                    SetOptionHighlighted(_options[0], HighlightTypes.Valid);
                }
                else
                {
                    FadeLastHighlightedOption();
                }
            } break;

            case SkillScopes.Area:
            {
                if (init)
                {
                    var option = new GridTargetingOption(Directions.None);
                    _options.Add(option);
                    _fakeBattler.EnableRequests.Add(TrackedRequestSources.CombatUI_GridTargetingHelper);
                }
                else if (_canHighlight)
                {
                    SetOptionHighlighted(_options[0], HighlightTypes.Clear);
                    Vector2i coord = VisualMap.WorldToCoord(_lastMousePos!.Value);
                    var option = GenerateAreaOption(_skill, coord);

                    if (option.Coords.Count > 0)
                    {
                        _options[0] = option;

                        Vector2i closestCoord = _participant.Area.ClosestPoint(_options[0].Coords);
                        int distToTarget = _participant.Area.Distance(closestCoord);

                        if (distToTarget > _skill.Range)
                        {
                            _fakeBattler.Move(closestCoord.ToArea(), _skill.Range);

                            if (_participant.Movement - _fakeBattler.LastPathLength >= 0)
                            {
                                SetOptionHighlighted(_options[0], HighlightTypes.Valid);
                            }
                            else
                            {
                                SetOptionHighlighted(_options[0], HighlightTypes.Invalid);
                            }
                        }
                        else
                        {
                            SetOptionHighlighted(_options[0], HighlightTypes.Valid);
                            _fakeBattler.ClearLastMove();
                        }

                        _lastHighlightOption = null;
                    }
                    else
                    {
                        _options[0].Coords.Clear();
                        _highlighter.Clear(_options[0].Coords);
                        _fakeBattler.ClearLastMove();
                    }
                }
                else
                {
                    _options[0].Coords.Clear();
                    _highlighter.Clear(_options[0].Coords);
                    _fakeBattler.ClearLastMove();
                }
            } break;

            case SkillScopes.Line:
            case SkillScopes.FirstInLine:
            case SkillScopes.AnimeLine:
            {
                if (init)
                {
                    _options.Add(GenerateLineOption(_participant, _skill, Directions.Up));
                    _options.Add(GenerateLineOption(_participant, _skill, Directions.Down));
                    _options.Add(GenerateLineOption(_participant, _skill, Directions.Left));
                    _options.Add(GenerateLineOption(_participant, _skill, Directions.Right));

                    foreach (var option in _options)
                    {
                        SetOptionHighlighted(option, HighlightTypes.Faded);
                    }
                }
                else if (_canHighlight)
                {
                    Vector2i coord = VisualMap.WorldToCoord(_lastMousePos!.Value);
                    Directions dir = CombatHelpers.CalculateFacing(_participant.Area, coord);
                    HighlightOptionWithDir(dir);
                }
                else
                {
                    FadeLastHighlightedOption();
                }
            } break;

            case SkillScopes.FrontBack:
            {
            } break;

            case SkillScopes.Charge:
            {
            } break;
        }

        return;

        GridTargetingOption GenerateSelfOption(SkillConfig skill)
        {
            var option = new GridTargetingOption(Directions.None);

            if (_skill.Radius > 0)
            {
                Area area = new Area(
                    new Vector2i(
                        Math.Max(0, _participant.Area.BottomLeft.X - _skill.Radius),
                        Math.Max(0, _participant.Area.BottomLeft.Y - _skill.Radius)),
                    new Vector2i(
                        Math.Min(_grid.Size.X - 1, _participant.Area.TopRight.X + _skill.Radius),
                        Math.Min(_grid.Size.Y - 1, _participant.Area.TopRight.Y + _skill.Radius)));

                foreach (var coord in area)
                {
                    if (!_runner.CanParticipantSeeCoord(_participant, coord))
                    {
                        continue;
                    }

                    option.Coords.Add(coord);
                }
            }

            return option;
        }

        GridTargetingOption GenerateAreaOption(SkillConfig skill, Vector2i coord)
        {
            Area area = VisualMap.CoordToWorldArea(coord, skill.Radius);
            var option = new GridTargetingOption(_participant.Area.CalculateFacing(area));

            foreach (var areaCoord in area)
            {
                if (!Helpers.IsCoordValid(areaCoord, _grid.Size))
                {
                    continue;
                }

                option.Coords.Add(areaCoord);
            }

            return option;
        }

        GridTargetingOption GenerateLineOption(CombatParticipant participant, SkillConfig skill, Directions direction)
        {
            Vector2i curr = direction switch
            {
                Directions.Up => participant.Area.GetTopLeft(),
                Directions.Down => participant.Area.BottomLeft,
                Directions.Left => participant.Area.BottomLeft,
                Directions.Right => participant.Area.GetBottomRight(),
                _ => default,
            };

            int length = skill.Range;
            int width = skill.Radius;
            bool vertical = direction is Directions.Up or Directions.Down;

            Vector2i size = new Vector2i(vertical ? width : 0, !vertical ? width : 0);
            Vector2i diff = Helpers.ToCoordAdjustment(direction);

            if (width > participant.Area.GetWidth())
            {
                int adjustment = (int)(width / 2f + participant.Area.GetWidth() / 2);

                if (vertical)
                {
                    curr.X -= adjustment;
                }
                else
                {
                    curr.Y -= adjustment;
                }
            }

            var option = new GridTargetingOption(direction);

            for (int i = 0; i < length; ++i)
            {
                curr += diff;
                Area area = new(curr, curr + size);

                bool anyInvalid = false;
                List<Vector2i>? validCoords = null;

                foreach (var coord in area)
                {
                    if (!Helpers.IsCoordValid(coord, _grid.Size))
                    {
                        anyInvalid = true;
                        continue;
                    }

                    if (_grid.IsNodeFlagSet(coord, NodeFlags.MajorObstacle))
                    {
                        anyInvalid = true;
                        continue;
                    }

                    validCoords ??= [];
                    validCoords.Add(coord);
                }

                if (validCoords == null)
                {
                    break;
                }

                if (anyInvalid
                    && skill.Scope is SkillScopes.AnimeLine or SkillScopes.FirstInLine)
                {
                    // some scopes can't continue with broken lines
                    break;
                }

                foreach (var coord in validCoords)
                {
                    option.Coords.Add(coord);
                }
            }

            return option;
        }

        void HighlightOptionWithDir(Directions dir)
        {
            if (_lastHighlightOption != null
                && _lastHighlightOption.Direction == dir)
            {
                return;
            }

            for (int i = 0; i < _options.Count; ++i)
            {
                if (_options[i].Direction != dir)
                {
                    continue;
                }

                SetOptionHighlighted(_options[i], HighlightTypes.Valid);
                return;
            }

            FadeLastHighlightedOption();
        }
    }

    private void SetOptionHighlighted(GridTargetingOption? option, HighlightTypes type)
    {
        if (option == null)
        {
            return;
        }

        switch (type)
        {
            case HighlightTypes.Valid:
            {
                FadeLastHighlightedOption();
                _lastHighlightOption = option;

                foreach (var coord in option.Coords)
                {
                    _highlighter.Highlight(coord, _highlightValidColor);
                }
            } break;

            case HighlightTypes.Invalid:
            {
                FadeLastHighlightedOption();
                _lastHighlightOption = option;

                foreach (var coord in option.Coords)
                {
                    _highlighter.Highlight(coord, _highlightInvalidColor);
                }
            } break;

            case HighlightTypes.Faded:
            {
                _lastHighlightOption = null;

                foreach (var coord in option.Coords)
                {
                    _highlighter.Highlight(coord, _fadedColor);
                }
            } break;

            case HighlightTypes.Clear:
            {
                _highlighter.Clear(option.Coords);

                if (_lastHighlightOption == option)
                {
                    _lastHighlightOption = null;
                }
            } break;
        }
    }

    private void FadeLastHighlightedOption()
    {
        SetOptionHighlighted(_lastHighlightOption, HighlightTypes.Faded);
    }
}
