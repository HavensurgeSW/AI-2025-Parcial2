using MKFinal.Navigation.Graph;
using MKFinal.Utils;
using System.Collections.Generic;
using System.Numerics;

namespace MKFinal.Navigation
{
    public class Pathfinder<NodeType> where NodeType : INode
    {

        private List<NodeType> graphNodes;

        private int gridMinX, gridMinY, gridWidth, gridHeight;

        private readonly PathfinderMovementType movementType;

        public Pathfinder(List<NodeType> nodes, int minX, int minY, int width, int height, PathfinderMovementType movementType = PathfinderMovementType.Villager)
        {
            graphNodes = nodes;
            gridMinX = minX;
            gridMinY = minY;
            gridWidth = width;
            gridHeight = height;
            this.movementType = movementType;
        }

        protected int Distance(NodeType A, NodeType B)
        {
            if (A is INode<Vector2> a && B is INode<Vector2> b)
            {
                Vector2 ca = a.GetCoordinate();
                Vector2 cb = b.GetCoordinate();

                if (gridWidth > 0 && gridHeight > 0)
                {
                    float dxRaw = Mathf.Abs(ca.X - cb.X);
                    float dyRaw = Mathf.Abs(ca.Y - cb.Y);

                    float dx = Mathf.Min(dxRaw, gridWidth - dxRaw);
                    float dy = Mathf.Min(dyRaw, gridHeight - dyRaw);

                    return Mathf.RoundToInt((dx + dy) * 100f);
                }                
                return Mathf.RoundToInt(Mathf.Abs(ca.X - cb.X) + Mathf.Abs(ca.Y - cb.Y));
            }

            return 0;
        }

        protected ICollection<NodeType> GetNeighbors(NodeType node)
        {
            var neighbors = new List<NodeType>();

            if (node == null || graphNodes == null)
                return neighbors;


            if (node is INode<Vector2> nodeWithCoord)
            {
                Vector2 coord = nodeWithCoord.GetCoordinate();

                // 4 direcciones cardinales
                Vector2[] deltas = new[]
                {
                new Vector2(1, 0),
                new Vector2(-1, 0),
                new Vector2(0, 1),
                new Vector2(0, -1)
            };

                foreach (var d in deltas)
                {
                    Vector2 neighborCoord = WrapCoordinate(new Vector2(coord.X + d.X, coord.Y + d.Y));
                    var neighborNode = FindNodeByCoordinate(neighborCoord);
                    if (neighborNode != null)
                        neighbors.Add(neighborNode);
                }
            }

            return neighbors;
        }

        protected bool IsBlocked(NodeType node)
        {
            return node.IsBlocked();
        }

        protected int MoveToNeighborCost(NodeType A, NodeType B)
        {
            if (B is MapNode mapNode)
            {
                if (movementType == PathfinderMovementType.Caravan)
                {
                    if (mapNode.IsMountain())
                        return 150;

                    if (mapNode.IsDesert())
                        return 115;
                }

                if (movementType == PathfinderMovementType.Builder && mapNode.IsMountain())
                    return 130;
            }

            return 100;
        }

        protected bool NodesEquals(NodeType A, NodeType B)
        {
            if (ReferenceEquals(A, B))
                return true;

            if (A == null || B == null)
                return false;

            if (A is INode<Vector2> a && B is INode<Vector2> b)
                return a.GetCoordinate() == b.GetCoordinate();

            return EqualityComparer<NodeType>.Default.Equals(A, B);
        }

        public List<NodeType> FindPath(NodeType startNode, NodeType destinationNode, ICollection<NodeType> graph)
        {
            graphNodes = new List<NodeType>(graph);

            NodeType start = FindOrAddGraphNode(graphNodes, startNode);
            NodeType goal = FindOrAddGraphNode(graphNodes, destinationNode);

            ComputeGridBounds();

            if (NodesEquals(start, goal))
            {
                graphNodes = null;
                return new List<NodeType> { start };
            }

            var openList = new List<NodeType>();
            var closedList = new HashSet<NodeType>();

            var gScore = new Dictionary<NodeType, int>();
            var fScore = new Dictionary<NodeType, int>();
            var parents = new Dictionary<NodeType, NodeType>();

            foreach (var node in graphNodes)
            {
                gScore[node] = int.MaxValue;
                fScore[node] = int.MaxValue;
            }

            gScore[start] = 0;
            fScore[start] = Distance(start, goal);

            openList.Add(start);

            while (openList.Count > 0)
            {

                NodeType current = openList[0];
                int currentIndex = 0;
                for (int i = 1; i < openList.Count; i++)
                {
                    var cand = openList[i];
                    int candF = fScore.ContainsKey(cand) ? fScore[cand] : int.MaxValue;
                    int curF = fScore.ContainsKey(current) ? fScore[current] : int.MaxValue;
                    if (candF < curF)
                    {
                        current = cand;
                        currentIndex = i;
                    }
                }

                openList.RemoveAt(currentIndex);
                closedList.Add(current);

                if (NodesEquals(current, goal))
                {
                    var result = GeneratePath(start, goal, parents);
                    graphNodes = null;
                    return result;
                }

                foreach (var neighbor in GetNeighbors(current))
                {
                    if (neighbor == null)
                        continue;

                    if (!graphNodes.Contains(neighbor))
                        continue;

                    if (IsBlocked(neighbor) || closedList.Contains(neighbor))
                        continue;

                    int currentG = gScore.ContainsKey(current) ? gScore[current] : int.MaxValue;
                    int stepCost = MoveToNeighborCost(current, neighbor);
                    int tentativeG = (currentG == int.MaxValue) ? int.MaxValue : currentG + stepCost;

                    if (!gScore.ContainsKey(neighbor) || tentativeG < gScore[neighbor])
                    {
                        parents[neighbor] = current;
                        gScore[neighbor] = tentativeG;
                        fScore[neighbor] = (tentativeG == int.MaxValue) ? int.MaxValue : tentativeG + Distance(neighbor, goal);

                        if (!openList.Contains(neighbor))
                            openList.Add(neighbor);
                    }
                }
            }

            // No path found
            graphNodes = null;
            return null;
        }

        private NodeType FindOrAddGraphNode(List<NodeType> nodes, NodeType probe)
        {
            if (probe == null)
                return default;

            if (probe is INode<Vector2> probeWithCoord)
            {
                Vector2 coord = probeWithCoord.GetCoordinate();
                foreach (var n in nodes)
                {
                    if (n is INode<Vector2> nWithCoord && nWithCoord.GetCoordinate() == coord)
                        return n;
                }
                nodes.Add(probe);
                return probe;
            }

            foreach (var n in nodes)
            {
                if (EqualityComparer<NodeType>.Default.Equals(n, probe))
                    return n;
            }
            nodes.Add(probe);
            return probe;
        }

        private List<NodeType> GeneratePath(NodeType start, NodeType goal, Dictionary<NodeType, NodeType> parents)
        {
            var path = new List<NodeType>();
            var current = goal;

            while (current != null && !NodesEquals(current, start))
            {
                path.Add(current);
                if (!parents.TryGetValue(current, out current))
                {
                    return null;
                }
            }

            if (current != null)
                path.Add(current);

            path.Reverse();
            return path;
        }

        private void ComputeGridBounds()
        {
            float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
            bool found = false;

            foreach (var n in graphNodes)
            {
                if (n is INode<Vector2> withCoord)
                {
                    Vector2 c = withCoord.GetCoordinate();
                    if (c.X < minX) minX = c.X;
                    if (c.X > maxX) maxX = c.X;
                    if (c.Y < minY) minY = c.Y;
                    if (c.Y > maxY) maxY = c.Y;
                    found = true;
                }
            }

            if (!found)
            {
                gridMinX = gridMinY = gridWidth = gridHeight = 0;
                return;
            }

            int minXi = (int)Mathf.FloorToInt(minX);
            int maxXi = (int)Mathf.CeilToInt(maxX);
            int minYi = (int)Mathf.FloorToInt(minY);
            int maxYi = (int)Mathf.CeilToInt(maxY);

            gridMinX = minXi;
            gridMinY = minYi;
            gridWidth = maxXi - minXi + 1;
            gridHeight = maxYi - minYi + 1;

            if (gridWidth < 0) gridWidth = 0;
            if (gridHeight < 0) gridHeight = 0;
        }

        private Vector2 WrapCoordinate(Vector2 input)
        {
            float wrappedX = (input.X - gridMinX) % gridWidth;
            if (wrappedX < 0) wrappedX += gridWidth;
            wrappedX += gridMinX;

            float wrappedY = (input.Y - gridMinY) % gridHeight;
            if (wrappedY < 0) wrappedY += gridHeight;
            wrappedY += gridMinY;

            return new Vector2(wrappedX, wrappedY);
        }

        private NodeType FindNodeByCoordinate(Vector2 coord)
        {
            foreach (var n in graphNodes)
            {
                if (n is INode<Vector2> withCoord && withCoord.GetCoordinate() == coord)
                    return n;
            }
            return default;
        }
    }

    public enum PathfinderMovementType
    {
        Villager,
        Builder,
        Caravan
    }
}
