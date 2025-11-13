using System;
using UnityEngine;
using System.Linq;

using KarplusParcial1.Graph;
using KarplusParcial1.RTSElements;
using KarplusParcial1.Pathfinding;
using KarplusParcial1.Graph.Core;
using System.Collections.Generic;
using KarplusParcial1.Graph.VoronoiAlgorithm;


namespace KarplusParcial1.Management
{
    public class GameManager : MonoBehaviour
    {
        public Vector2IntGraph<Node<Vector2Int>> graph;
        public GraphView GV;
        FoodManager FM = new FoodManager();
        SimulationManager SM = new SimulationManager();
        Brainframe testBrain; // no field-time construction

        //EX GRAPH VIEW STUFF
        // Para evitar tener que hacer finds, me guardo los SpriteRenderers
        private Dictionary<Vector2Int, MeshRenderer> tileRenderers = new Dictionary<Vector2Int, MeshRenderer>(capacity: 0);
            public Dictionary<Vector2Int, Vector2Int> nearestMineLookup = new Dictionary<Vector2Int, Vector2Int>();
            float tileSpacing = 1.0f;
            public bool wrapWorld = false;


        public float TileSpacing { get { return tileSpacing; } }
        

        [SerializeField] Vector2Int mapDimensions = new Vector2Int(50, 50);
        [SerializeField] GameObject tilePrefab;
        [SerializeField] GameObject herbivorePrefab;
        [SerializeField] Material foodMaterial;

        [SerializeField] int populationSize = 50;
        [SerializeField] int turnsPerGeneration = 30;

        private volatile bool voronoiNeedsUpdate = false;

        private void Awake()
        {      
            mapDimensions = new Vector2Int(50,50);
            graph = new Vector2IntGraph<Node<Vector2Int>>(mapDimensions.x, mapDimensions.y);
         
            GV = new GraphView();
            SM = new SimulationManager();

            // initialize ECS and systems once, here
            SM.Init();

            // create testBrain AFTER ECS is initialized
            testBrain = new Brainframe(4, new int[] { 0 }, 2);

            GV.graph = graph;
            GV.mapSize = mapDimensions;
            GV.AssignFoodManager(FM);
            InstantiateTiles();
            AdjustCameraToGrid();

            FM.CreatePlants(10, mapDimensions);
            ColorWithVoronoi();
            ColorFoods();

            SpawnHerbivore();
            //SpawnCaravan();
        }

        private void Update()
        {
            SM.Tick(Time.deltaTime);

            // quick check for your testBrain
            if (testBrain != null)
            {
                try
                {
                    var outputs = testBrain.GetOutputs();
                    string outStr = outputs != null && outputs.Length > 0 ? string.Join(", ", outputs) : "null/empty";
                    Debug.Log($"[GameManager] testBrain Entity={testBrain.EntityId} outputs=[{outStr}]");
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[GameManager] testBrain debug failed: {ex.Message}");
                }
            }

            if (voronoiNeedsUpdate)
            {
                voronoiNeedsUpdate = false;
                if (GV != null)
                {
                    ColorWithVoronoi();
                    ColorFoods();
                }
            }

        }

        private void OnDestroy()
        {
           
        }

        private void OnMineDepleted(GoldMine mine)
        {
            voronoiNeedsUpdate = true;
        }

        private void AdjustCameraToGrid()
        {
            Camera cam = Camera.main;
            float centerX = (mapDimensions.x - 1) / 2f;
            float centerY = (mapDimensions.y - 1) / 2f;
            cam.transform.position = new Vector3(centerX, centerY, cam.transform.position.z);

            float aspect = cam.aspect;
            float sizeX = mapDimensions.x / (2f * aspect);
            float sizeY = mapDimensions.y / 2f;
            cam.orthographicSize = Mathf.Max(sizeX, sizeY) + 1f;
        }

        public void SpawnHerbivore()
        {
            GameObject instance = Instantiate(herbivorePrefab, new Vector3(0, 0, 0), Quaternion.identity);
            var h = instance.GetComponent<HerbView>();
            if (h != null)
            {
                h.CreateAgent(SM, GV, null, testBrain, null, null);
                SM.RegisterAgent(h.herb);
            }
        }    

        public void InstantiateTiles()
        {
            if (graph == null || graph.nodes == null) return;
            if (tilePrefab == null) { Debug.LogWarning("GraphView.InstantiateTiles: tilePrefab is null."); return; }

            tileRenderers.Clear();
            tileRenderers = new Dictionary<Vector2Int, MeshRenderer>(graph.nodes.Count);

            foreach (var node in graph.nodes)
            {
                Vector2Int coord = node.GetCoordinate();
                Vector3 pos = new Vector3(coord.x * tileSpacing, coord.y * tileSpacing, 1);
                GameObject tile = Instantiate(tilePrefab, pos, Quaternion.identity, this.transform);
                tile.name = $"Tile_{coord.x}_{coord.y}";

                var mr = tile.GetComponent<MeshRenderer>();
                if (mr != null)
                {
                    tileRenderers[coord] = mr;
                }
            }
        }

        public void ColorWithVoronoi()
        {
            if (graph == null || graph.nodes == null) return;

            var sites = new List<Vector2Int>();
            foreach (var f in FM.ActivePlants)
            {
                if (f == null) continue;
                if (f.currentFood <= 0) continue; 
                sites.Add(f.Position);
            }

            if (sites.Count == 0)
            {
                nearestMineLookup.Clear();
                ColorFoods();
                return;
            }

            nearestMineLookup = Voronoi.ComputeNearestLookupByClipping(graph, sites, mapDimensions, wrapWorld);

            int width = Math.Max(1, mapDimensions.x);
            int height = Math.Max(1, mapDimensions.y);
            var blocked = new HashSet<Vector2Int>(graph.nodes.Count);
            foreach (var n in graph.nodes) if (n.IsBlocked()) blocked.Add(n.GetCoordinate());

            foreach (var node in graph.nodes)
            {
                var coord = node.GetCoordinate();
                if (blocked.Contains(coord)) continue;
                if (nearestMineLookup.ContainsKey(coord)) continue;

                long bestDistSq = long.MaxValue;
                Vector2Int bestSite = new Vector2Int(-1, -1);
                for (int i = 0; i < sites.Count; i++)
                {
                    var s = sites[i];
                    int dx = WrappedDelta(coord.x, s.x, width, wrapWorld);
                    int dy = WrappedDelta(coord.y, s.y, height, wrapWorld);
                    long distSq = (long)dx * dx + (long)dy * dy;
                    if (distSq < bestDistSq)
                    {
                        bestDistSq = distSq;
                        bestSite = s;
                    }
                }

                if (bestSite.x != -1)
                    nearestMineLookup[coord] = bestSite;
            }

            foreach (var node in graph.nodes)
            {
                var coord = node.GetCoordinate();
                if (nearestMineLookup.TryGetValue(coord, out Vector2Int owner))
                {
                    node.SetNearestMine(owner);
                }
                else
                {
                    node.ClearNearestMine();
                }
            }

            var foodColors = new Dictionary<Vector2Int, Color>();
            foreach (var s in sites)
            {
                int key = (s.x * 73856093) ^ (s.y * 19349663);
                int nonNeg = key & 0x7FFFFFFF;
                float hue = (nonNeg % 360) / 360f;
                foodColors[s] = Color.HSVToRGB(hue, 0.6f, 0.95f);
            }

            foreach (var node in graph.nodes)
            {
                Vector2Int coord = node.GetCoordinate();
                MeshRenderer sr = null;
                tileRenderers.TryGetValue(coord, out sr);

                if (sr == null)
                {
                    var child = transform.Find($"Tile_{coord.x}_{coord.y}");
                    if (child != null) sr = child.GetComponent<MeshRenderer>();
                }
                if (sr == null) continue;

                // Cambia MM.GetMineAt por FM.byPosition
                if (FM.Plants.Any(f => f.Position == coord && f.currentFood > 0))
                {
                    sr.material.color = Color.green; // O el color que prefieras para comida
                    continue;
                }

                if (node.IsBlocked())
                {
                    sr.material.color = Color.red;
                    continue;
                }

                if (nearestMineLookup.TryGetValue(coord, out Vector2Int ownerPos) && foodColors.TryGetValue(ownerPos, out Color c))
                {
                    sr.material.color = c;
                    continue;
                }

                sr.material.color = Color.white;
            }
        }
        
        public void SetSpacing(float s) { tileSpacing = s; }             

        private static int WrappedDelta(int a, int b, int size, bool wrap)
        {
            int d = a - b;
            int abs = d >= 0 ? d : -d;
            if (!wrap || size <= 0) return abs;
            int alt = size - abs;
            return Math.Min(abs, alt);
        }
        public void ColorFoods()
        {
            if (graph == null || graph.nodes == null) return;
            if (FM == null) return;

            foreach (var node in graph.nodes)
            {
                Vector2Int coord = node.GetCoordinate();
                if (tileRenderers.TryGetValue(coord, out var sr) && sr != null)
                {
                    
                    if (FM.GetPlantAt(coord) != null)
                    {                   
                        sr.material = foodMaterial;
                    }
                }                
            }
        }
    }


}
