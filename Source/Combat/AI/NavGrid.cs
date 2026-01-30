using Aleya.Math;
using RPG.Core;
using System.Diagnostics.CodeAnalysis;

namespace RPG.Combat.AI;

internal class NavGrid
{
    private class Node
    {
        public Vector2i Coord;
        public Node? Parent;
        public Bitset Flags;

        /// <summary>The total number of edges traversed from the start to this node.</summary>
        public int ECost;

        /// <summary>The cumulative cost of all the edges traversed from the start to this node.</summary>
        public int GCost;

        /// <summary>A rough estimate of the remaining cost to reach the goal from this node.</summary>
        public int HCost;

        /// <summary>The estimated total cost of the cheapest path from the start to goal passing through this node.</summary>
        public int FCost => GCost + HCost;

        public Node(Vector2i position)
        {
            Coord = position;
        }
    }

    public Area Area { get; }
    public Vector2i Size { get; }

    private readonly Node[] _nodes;

    public NavGrid(Vector2i size)
    {
        Area = new Area(new Vector2i(0, 0), new Vector2i(size.X - 1, size.Y - 1));
        Size = size;

        int totalNumTiles = size.Product();
        _nodes = new Node[totalNumTiles];

        for (int i = 0; i < totalNumTiles; ++i)
        {
            _nodes[i] = new Node(Helpers.IndexToCoord(i, size.X));
        }
    }

    public bool IsNodeFlagSet(Vector2i coord, NodeFlags flag)
    {
        if (!TryGetNode(coord, out var node))
        {
            return false;
        }

        return node.Flags.IsFlagSet((int)flag);
    }

    public bool IsNodeFlagSet(Area area, NodeFlags flag)
    {
        foreach (Vector2i coord in area)
        {
            if (IsNodeFlagSet(coord, flag))
            {
                return true;
            }
        }

        return false;
    }

    public bool IsCoordWalkable(Vector2i coord, TravelFlags travelFlags = TravelFlags.None)
    {
        if (!Area.Contains(coord))
        {
            return false;
        }

        if (!travelFlags.HasFlag(TravelFlags.Ethereal)
            && IsNodeFlagSet(coord, NodeFlags.MajorObstacle))
        {
            return false;
        }

        if (!travelFlags.HasFlag(TravelFlags.Flying)
            && IsNodeFlagSet(coord, NodeFlags.MinorObstacle))
        {
            return false;
        }

        return true;
    }

    public bool IsAreaWalkable(Area area, TravelFlags travelFlags = TravelFlags.None)
    {
        if (!Area.Contains(area))
        {
            return false;
        }

        foreach (Vector2i coord in area)
        {
            if (!IsCoordWalkable(coord, travelFlags))
            {
                return false;
            }
        }

        return true;
    }

    public void SetNodeFlag(Vector2i coord, NodeFlags flag, bool value)
    {
        if (!TryGetNode(coord, out var node))
        {
            return;
        }

        node.Flags.SetFlag((int)flag, value);
    }

    public void SetNodeFlag(Area area, NodeFlags flag, bool value)
    {
        foreach (Vector2i coord in area)
        {
            SetNodeFlag(coord, flag, value);
        }
    }

    public void SetNodeFlag(IEnumerable<Area>? areas, NodeFlags flag, bool value)
    {
        if (areas == null)
        {
            return;
        }

        foreach (Area area in areas)
        {
            SetNodeFlag(area, flag, value);
        }
    }

    public bool CanTravelFromCoord(Vector2i start, Directions direction, TravelFlags travelFlags = TravelFlags.None)
    {
        if (!TryGetNode(start, out _))
        {
            return false;
        }

        if (!TryGetNode(start + direction.ToCoordAdjustment(), out var neighborNode))
        {
            return false;
        }

        if (!travelFlags.HasFlag(TravelFlags.Ethereal)
            && neighborNode.Flags.IsFlagSet((int)(NodeFlags.MajorObstacle | NodeFlags.TempBlocked)))
        {
            return false;
        }

        if (!travelFlags.HasFlag(TravelFlags.Flying)
            && neighborNode.Flags.IsFlagSet((int)NodeFlags.MinorObstacle))
        {
            return false;
        }

        return true;
    }

    public bool CanTravelFromArea(Area area, Directions direction, TravelFlags travelFlags = TravelFlags.None)
    {
        if (!Area.Contains(area))
        {
            return false;
        }

        foreach (Vector2i coord in area)
        {
            if (!CanTravelFromCoord(coord, direction, travelFlags))
            {
                return false;
            }
        }

        return true;
    }

    public Area[]? FindPath(Area start, Area goal, int arrivalDist = 0)
    {
        if (!Area.Contains(start))
        {
            return null;
        }

        if (!Area.Contains(goal))
        {
            return null;
        }

        if (arrivalDist == 0
            && start.DistanceEnvelop(goal) <= arrivalDist)
        {
            return null;
        }
        else if (arrivalDist > 0
            && start.Distance(goal) <= arrivalDist)
        {
            return null;
        }

        foreach (Vector2i coord in start)
        {
            TryGetNode(coord, out var curr);
            curr!.Parent = null;
            curr.ECost = 0;
            curr.GCost = 0;
            curr.HCost = coord.Distance(goal);
        }

        TryGetNode(start.BottomLeft, out var startNode);
        Log.Assert(startNode != null, LogChannel.NavGrid, $"FindPath - startNode was null");

        List<Node> openSet = [startNode];
        List<Area> closedSet = [];
        int size = start.GetWidth();

        while (openSet.Count > 0)
        {
            Node curr = openSet[0];

            // find lowest F-cost node
            for (int i = 1; i < openSet.Count; ++i)
            {
                Node node = openSet[i];

                if (node.FCost < curr.FCost
                    ||
                    node.FCost == curr.FCost
                    && node.HCost < curr.HCost)
                {
                    curr = node;
                }
            }

            Area currArea = new(curr.Coord, curr.Coord + start.GetSize());
            int remainingDist = arrivalDist == 0
                ? currArea.DistanceEnvelop(goal)
                : currArea.Distance(goal);

            if (remainingDist <= arrivalDist)
            {
                bool isPartiallyBlocked = false;

                foreach (Vector2i coord in currArea)
                {
                    if (!TryGetNode(coord, out var node))
                    {
                        continue;
                    }

                    if (node.Flags.IsFlagSet((int)NodeFlags.TempPartiallyBlocked))
                    {
                        isPartiallyBlocked = true;
                        break;
                    }
                }

                if (!isPartiallyBlocked)
                {
                    return RetracePath(curr!, start.GetSize(), curr.ECost);
                }
            }

            openSet.Remove(curr);
            closedSet.Add(currArea);

            Vector2i prevDiff = curr.Parent != null
                ? curr.Parent.Coord - curr.Coord
                : default;

            for (int i = 0; i < 4; ++i)
            {
                Directions testDir = (Directions)(1 << i);

                if (!CanTravelFromArea(currArea, testDir))
                {
                    continue;
                }

                Vector2i diff = testDir.ToCoordAdjustment();
                Vector2i testCoord = curr.Coord + diff;
                Area testArea = new(testCoord, testCoord + start.GetSize());

                if (closedSet.Contains(testArea))
                {
                    continue;
                }

                int tentativeGCost = curr.GCost + 10;

                if (prevDiff == -diff)
                {
                    // favor moving in the same direction
                    tentativeGCost -= 5;
                }

                Node? neighbor = openSet.Find(elem => elem.Coord == testCoord);
                bool wasNeighborInOpenSet = neighbor != null;

                if (!wasNeighborInOpenSet || tentativeGCost < neighbor!.GCost)
                {
                    if (!wasNeighborInOpenSet)
                    {
                        TryGetNode(testCoord, out neighbor);
                    }

                    neighbor!.Parent = curr;
                    neighbor.GCost = tentativeGCost;
                    neighbor.ECost = curr.ECost + 1;
                    neighbor.HCost = neighbor.Coord.Distance(goal);

                    if (!wasNeighborInOpenSet)
                    {
                        openSet.Add(neighbor);
                    }
                }
            }
        }

        return null;
    }

    private Area[] RetracePath(Node? node, Vector2i agentSize, int steps)
    {
        var path = new Area[steps + 1];

        for (int i = steps; i >= 0; --i)
        {
            path[i] = new Area(node!.Coord, node.Coord + agentSize);
            node = node.Parent;
        }

        return path;
    }

    private bool TryGetNode(Vector2i coord, [NotNullWhen(returnValue: true)] out Node? node)
    {
        if (!Helpers.IsCoordValid(coord, Size))
        {
            node = null;
            return false;
        }

        int index = Helpers.CoordToIndex(coord, Size.X);
        node = _nodes[index];

        return true;
    }
}
