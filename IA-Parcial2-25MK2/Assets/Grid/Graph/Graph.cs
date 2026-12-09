using System.Collections.Generic;
using System.Numerics;
using System;
using System.Net.NetworkInformation;

namespace MKFinal.Navigation.Graph
{
    public class Graph<NodeType>
    where NodeType : INode<Vector2>, INode, new()
    {
        public List<NodeType> nodes = new List<NodeType>();
        int sizeX = 10;
        int sizeY = 10;

        public Graph()
        {
            for (int i = 0; i < sizeX; i++)
            {
                for (int j = 0; j < sizeY; j++)
                {
                    NodeType node = new NodeType();
                    node.SetCoordinate(new Vector2(i, j));
                    nodes.Add(node);      
                    
                }
            }
        }

        public Graph(int width, int height)
        {
            sizeX = width;
            sizeY = height;
            for (int i = 0; i < width; i++)
            {
                for (int j = 0; j < height; j++)
                {
                    NodeType node = new NodeType();
                    node.SetCoordinate(new Vector2(i, j));
                    nodes.Add(node);      
                    
                }
            }
        }

        public NodeType GetNodeAt(Vector2 coord)
        {
            foreach (var node in nodes)
            {
                if (node.GetCoordinate().Equals(coord))
                    return node;
            }
            return default;
        }

        public List<MapNode> GetNeighbors(MapNode node)
        {
            var neighbors = new List<MapNode>();

            if (node == null)
                return neighbors;

            Vector2 coordinate = node.GetCoordinate();

            for (int xOffset = -1; xOffset <= 1; xOffset++)
            {
                for (int yOffset = -1; yOffset <= 1; yOffset++)
                {
                    if (xOffset == 0 && yOffset == 0)
                        continue;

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
            var graph = new Graph<MapNode>();
            graph.nodes.Clear();

            int height = map.GetLength(0);
            int width = map.GetLength(1);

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
        public Vector2 GetGraphDimensions() { 
            return new Vector2(sizeX, sizeY);
        }
    }
}


