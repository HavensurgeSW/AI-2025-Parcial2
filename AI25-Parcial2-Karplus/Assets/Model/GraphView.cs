using System;
using System.Collections.Generic;
using UnityEngine;
using KarplusParcial1.Management;
using KarplusParcial1.Graph.Core;
using KarplusParcial1.Graph.VoronoiAlgorithm;

namespace KarplusParcial1.Graph
{
    public class GraphView
    {
        public FoodManager foodManager = new FoodManager();
        float tileSpacing = 1.0f;

        public Dictionary<Vector2Int, Vector2Int> nearestFoodLookup = new Dictionary<Vector2Int, Vector2Int>();
        public bool wrapWorld = false;
        public Vector2Int mapSize = new Vector2Int(0, 0);

        // Para evitar tener que hacer finds, me guardo los SpriteRenderers
        private Dictionary<Vector2Int, MeshRenderer> tileRenderers = new Dictionary<Vector2Int, MeshRenderer>(capacity: 0);

        public float TileSpacing { get { return tileSpacing; } }

        public Vector2IntGraph<Node<Vector2Int>> graph;

        public bool TryGetNearestPlantAt(Vector2Int coord, out Vector2Int plantCoordinate)
        {
            plantCoordinate = default;
            if (nearestFoodLookup != null && nearestFoodLookup.TryGetValue(coord, out Vector2Int lookup))
            {
                plantCoordinate = lookup;
                return true;
            }

            if (foodManager != null)
            {
                var m = foodManager.FindNearest(coord);
                if (m != null)
                {
                    plantCoordinate = m.Position;
                    return true;
                }
            }

            return false;
        }

        public Node<Vector2Int> GetNodeAt(Vector2Int coord)
        {
            if (graph == null || graph.nodes == null) return null;
            return graph.nodes.Find(n => n.GetCoordinate().Equals(coord));
        }
        public void AssignFoodManager(FoodManager fm) {
            foodManager = fm;
        }

    }
}