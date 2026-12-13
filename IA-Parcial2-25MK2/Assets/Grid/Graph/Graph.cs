using System;
using System.Collections.Generic;
using System.Numerics;

namespace MKFinal.Navigation.Graph
{
    public class Graph<NodeType>
        where NodeType : INode<Vector2>, INode, new()
    {
        public List<NodeType> nodes = new List<NodeType>();

        private int sizeX = 10;
        private int sizeY = 10;

        public Graph()
            : this(10, 10)
        {
        }

        public Graph(int width, int height)
        {
            sizeX = width;
            sizeY = height;

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    NodeType node = new NodeType();
                    node.SetCoordinate(new Vector2(x, y));
                    nodes.Add(node);
                }
            }
        }

        public NodeType GetNodeAt(Vector2 coordinate)
        {
            foreach (NodeType node in nodes)
            {
                if (node.GetCoordinate().Equals(coordinate))
                    return node;
            }

            return default;
        }

        public List<MapNode> GetNeighbors(MapNode node)
        {
            List<MapNode> neighbors = new List<MapNode>();

            if (node == null)
                return neighbors;

            Vector2 coordinate = node.GetCoordinate();

            for (int xOffset = -1; xOffset <= 1; xOffset++)
            {
                for (int yOffset = -1; yOffset <= 1; yOffset++)
                {
                    if ((xOffset == 0 && yOffset == 0) ||
                        (xOffset != 0 && yOffset != 0))
                    {
                        continue;
                    }

                    NodeType candidate = GetNodeAt(
                        new Vector2(coordinate.X + xOffset, coordinate.Y + yOffset));

                    if (candidate is MapNode mapNode)
                        neighbors.Add(mapNode);
                }
            }

            return neighbors;
        }

        public static Graph<MapNode> BuildMapFromArray(int[,] map)
        {
            if (map == null)
                throw new ArgumentNullException(nameof(map));

            int height = map.GetLength(0);
            int width = map.GetLength(1);

            Graph<MapNode> graph = new Graph<MapNode>(width, height);
            graph.nodes.Clear();

            for (int row = 0; row < height; row++)
            {
                for (int column = 0; column < width; column++)
                {
                    NodeTerrain terrain = map[row, column] switch
                    {
                        0 => NodeTerrain.Plains,
                        1 => NodeTerrain.Mountain,
                        2 => NodeTerrain.Desert,
                        3 => NodeTerrain.Water,
                        _ => NodeTerrain.Plains
                    };

                    graph.nodes.Add(
                        new MapNode(new Vector2(column, row), terrain));
                }
            }

            return graph;
        }

        public static Graph<MapNode> BuildProposedMap()
        {
            int[,] template =
            {
                { 1, 1, 1, 1, 1, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0 },
                { 1, 1, 1, 1, 0, 0, 0, 0, 0, 0, 0, 1, 1, 0, 0, 0, 0, 0, 0, 0 },
                { 1, 1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 2, 0, 0 },
                { 1, 1, 0, 0, 0, 1, 0, 0, 1, 0, 0, 0, 0, 0, 1, 0, 0, 2, 0, 0 },
                { 1, 1, 1, 0, 1, 0, 0, 1, 1, 1, 0, 0, 0, 0, 0, 0, 0, 1, 0, 0 },
                { 1, 0, 0, 0, 0, 0, 1, 0, 0, 1, 1, 0, 0, 2, 2, 0, 0, 0, 0, 0 },
                { 0, 3, 0, 0, 0, 0, 1, 2, 0, 0, 0, 0, 1, 2, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 1, 1, 0, 0, 2, 0, 0, 0, 0, 2, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 3, 3, 0, 0, 0, 0, 0, 2, 3, 3, 2, 2, 0, 1, 1, 0, 0, 0, 0 },
                { 0, 3, 0, 1, 0, 0, 0, 0, 3, 3, 0, 0, 0, 2, 0, 1, 1, 0, 0, 1 },
                { 0, 0, 0, 2, 1, 0, 0, 0, 3, 3, 0, 0, 0, 2, 0, 0, 0, 3, 3, 0 },
                { 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 3, 0, 0, 0, 0, 0, 1, 3, 0, 0 },
                { 3, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 2, 0, 0, 3, 1, 2, 0 },
                { 0, 0, 0, 1, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 },
                { 0, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 2 },
                { 0, 2, 0, 0, 0, 0, 1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 2, 2, 2 },
                { 0, 0, 1, 2, 0, 0, 1, 0, 2, 0, 0, 0, 1, 0, 0, 1, 2, 2, 2, 2 },
                { 0, 0, 2, 2, 0, 1, 0, 0, 0, 0, 0, 0, 1, 2, 2, 2, 2, 2, 2, 2 },
                { 0, 1, 2, 0, 0, 0, 2, 0, 0, 0, 0, 0, 2, 2, 2, 2, 2, 1, 3, 2 },
                { 0, 0, 0, 0, 0, 2, 2, 0, 0, 0, 1, 0, 2, 2, 2, 2, 2, 2, 2, 2 }
            };

            const int scale = 5;
            int[,] map = new int[
                template.GetLength(0) * scale,
                template.GetLength(1) * scale];

            for (int row = 0; row < map.GetLength(0); row++)
            {
                for (int column = 0; column < map.GetLength(1); column++)
                {
                    map[row, column] = template[row / scale, column / scale];
                }
            }

            return BuildMapFromArray(map);
        }

        public static Graph<MapNode> BuildPlainsMap()
        {
            int[,] template =
            {
                { 0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0 },
                { 0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0 },
                { 0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0 },
                { 0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0 },
                { 0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0 },
                { 0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0 },
                { 0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0 },
                { 0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0 },
                { 0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0 },
                { 0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0 },
                { 0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0 },
                { 0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0 },
                { 0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0 },
                { 0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0 },
                { 0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0 },
                { 0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0 },
                { 0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0 },
                { 0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0 },
                { 0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0 },
                { 0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0 }
            };

            const int scale = 5;
            int[,] map = new int[
                template.GetLength(0) * scale,
                template.GetLength(1) * scale];

            for (int row = 0; row < map.GetLength(0); row++)
            {
                for (int column = 0; column < map.GetLength(1); column++)
                {
                    map[row, column] = template[row / scale, column / scale];
                }
            }

            return BuildMapFromArray(map);
        }

        public Vector2 GetGraphDimensions()
        {
            return new Vector2(sizeX, sizeY);
        }
    }
}


