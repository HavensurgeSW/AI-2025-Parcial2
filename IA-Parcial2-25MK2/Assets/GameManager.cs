using IA_Library_MK2;
using IA_Library_MK2.Entities;
using IA_Library_MK2.NN;
using MKFinal.Navigation.Graph;
using MKFinal.World;
using MKFinal.Entities;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using VoronoiCoordinate = MKFinal.Utils.Utils.Vector2Int;

public class GameManager : MonoBehaviour
{
    private Simulation simulation;
    private Graph<MapNode> graph;

    [SerializeField] private Vector2Int gridSize = new Vector2Int(100, 100);
    [SerializeField] private float cellSize = 1.0f;
    [SerializeField] private int maxTurnsPerGen = 100;

    [SerializeField] private Mesh cube;
    [SerializeField] private Mesh sphere;
    [SerializeField] private Mesh capsule;
    [SerializeField] private Material herbMaterial;
    [SerializeField] private Material happyHerbMaterial;
    [SerializeField] private Material carcassMaterial;

    [SerializeField] private Material carnMaterial;

    [SerializeField] private Material plainsMaterial;
    [SerializeField] private Material lakeMaterial;
    [SerializeField] private Material mountainMaterial;
    [SerializeField] private Material desertMaterial;

    [SerializeField] private Material forestMaterial;
    [SerializeField] private Material depletedForestMaterial;
    [SerializeField] private Material goldMineMaterial;

    [SerializeField] private Material townCenterMaterial;
    [SerializeField] private Material villagerMaterial;
    [SerializeField] private Material caravanMaterial;
    [SerializeField] private Material builderMaterial;
    [SerializeField] private Material wonderMaterial;


    [SerializeField, Range(1, 5)] private int voronoiDiagramToShow = 1;


    [SerializeField] private TMPro.TextMeshProUGUI generationText;
    [SerializeField] private TMPro.TextMeshProUGUI turnText;
    [SerializeField] private TMPro.TextMeshProUGUI townCenterResourcesText;

    private BrainModel herbStateBrain;
    private BrainModel herbMoveBrain;
    private BrainModel herbEscapeBrain;
    private BrainModel herbEatBrain;

    private BrainModel carnStateBrain;
    private BrainModel carnMoveBrain;
    private BrainModel carnEatBrain;

    public float herbBias = 0f;
    public float herbP = 1.0f;
    public float carnBias = 0f;
    public float carnP = 1.0f;

    private bool run = true;

    private void Awake()
    {
        Application.runInBackground = true;

        graph = Graph<MapNode>.BuildProposedMap();

        herbStateBrain = new BrainModel(7, new int[] { }, 3, herbBias, 0.5f);
        herbMoveBrain = new BrainModel(4, new int[] { 3, 3 }, 5, herbBias, herbP);
        herbEatBrain = new BrainModel(5, new int[] { 5, 5 }, 5, herbBias, herbP);
        herbEscapeBrain = new BrainModel(4, new int[] { 3, 3 }, 5, herbBias, herbP);

        carnStateBrain = new BrainModel(5, new int[] { }, 2, carnBias, carnP);
        carnMoveBrain = new BrainModel(4, new int[] { 3, 3 }, 5, carnBias, carnP);
        carnEatBrain = new BrainModel(5, new int[] { 2 }, 2, carnBias, carnP);

        List<BrainModel> herbData = new List<BrainModel>
        {
            herbStateBrain,
            herbMoveBrain,
            herbEscapeBrain,
            herbEatBrain
        };

        List<BrainModel> carnData = new List<BrainModel>
        {
            carnStateBrain,
            carnMoveBrain,
            carnEatBrain
        };

        simulation = new Simulation(graph, maxTurnsPerGen, herbData, carnData);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
            simulation.UpdateSimulation(Time.deltaTime);

        if (Input.GetKeyDown(KeyCode.R))
            run = !run;

        if (run)
            simulation.UpdateSimulation(Time.deltaTime);

        generationText.text = $"Generation: {simulation.currentGeneration}";
        turnText.text = $"Turn: {simulation.currentTurn}/{maxTurnsPerGen}";

        UpdateTownCenterResourcesText();
    }

    private void OnRenderObject()
    {
        if (simulation == null || graph == null)
            return;

        DrawEntities();
        //DrawVoronoi(voronoiDiagramToShow);
    }

    private void DrawEntities()
    {
        foreach (MapNode node in graph.nodes)
        {
            ResourceNode resource = node.ResourceNode;

            Material terrainMaterial = node.Terrain switch
            {
                NodeTerrain.Plains => plainsMaterial,
                NodeTerrain.Water => lakeMaterial,
                NodeTerrain.Mountain => mountainMaterial,
                NodeTerrain.Desert => desertMaterial,
                _ => null
            };

            System.Numerics.Vector2 coordinate = node.GetCoordinate();
            Vector3 position = GridToWorld(coordinate.X, coordinate.Y);

            DrawSquare(position, terrainMaterial, cellSize);

            Material resourceMaterial = null;
            if (resource != null)
            {
                resourceMaterial = resource.Kind switch
                {
                    ResourceKind.Wood => resource.IsDepleted
                        ? depletedForestMaterial
                        : forestMaterial,
                    ResourceKind.Gold => goldMineMaterial,
                    _ => null
                };
            }

            if (resourceMaterial != null)
            {
                Vector3 resourcePosition = position;
                resourcePosition.z -= 1.0f;

                DrawSquare(
                    resourcePosition,
                    resourceMaterial,
                    cellSize * 0.75f);
            }
        }

        foreach (Wonder wonder in simulation.wonders)
        {
            foreach (MapNode footprintNode in wonder.Footprint)
            {
                System.Numerics.Vector2 coordinate = footprintNode.GetCoordinate();
                Vector3 position = GridToWorld(coordinate.X, coordinate.Y);
                position.z -= 1.0f;

                DrawSquare(position, wonderMaterial, cellSize);
            }
        }

        foreach (TownCenter townCenter in simulation.townCenters)
        {
            System.Numerics.Vector2 coordinate = townCenter.Location.GetCoordinate();
            DrawSquare(
                GridToWorld(coordinate.X, coordinate.Y),
                townCenterMaterial,
                cellSize);

            foreach (BaseEntity unit in townCenter.Units)
            {
                Material unitMaterial = unit switch
                {
                    Villager => villagerMaterial,
                    Caravan => caravanMaterial,
                    Builder => builderMaterial,
                    _ => null
                };

                if (unitMaterial == null)
                    continue;

                Vector3 unitPosition = GridToWorld(unit.position.X, unit.position.Y);
                unitPosition.z -= 1f;

                DrawSquare(unitPosition, unitMaterial, cellSize * 0.8f);
            }
        }


        foreach (Herbivore agent in simulation.herbivores)
        {
            Vector3 position = GridToWorld(agent.position.x, agent.position.y);

            if (agent.canBeEatenByScav)
            {
                DrawSquare(position, carcassMaterial, cellSize);
            }
            else if (agent.hasEaten)
            {
                DrawSquare(position, happyHerbMaterial, cellSize);
            }
            else
            {
                DrawSquare(position, herbMaterial, cellSize);
            }
        }

        foreach (Carnivore agent in simulation.carnivores)
        {
            DrawCapsule(
                GridToWorld(agent.position.x, agent.position.y),
                carnMaterial,
                new Vector3(cellSize, cellSize * 0.5f, cellSize));
        }
    }

    private Vector3 GridToWorld(float x, float y)
    {
        return new Vector3(x * cellSize, y * cellSize, 0f);
    }

    private void DrawSquare(Vector3 position, Material material, float squareSize)
    {
        if (material == null || cube == null)
            return;

        material.SetPass(0);
        Matrix4x4 matrix = Matrix4x4.TRS(
            position,
            Quaternion.identity,
            new Vector3(squareSize, squareSize, squareSize));

        Graphics.DrawMeshNow(cube, matrix);
    }

    private void DrawSphere(Vector3 position, Material material, float radius)
    {
        if (material == null || sphere == null)
            return;

        material.SetPass(0);
        Matrix4x4 matrix = Matrix4x4.TRS(
            position,
            Quaternion.identity,
            new Vector3(radius, radius, radius));

        Graphics.DrawMeshNow(sphere, matrix);
    }

    private void DrawCapsule(Vector3 position, Material material, Vector3 scale)
    {
        if (material == null || capsule == null)
            return;

        material.SetPass(0);
        Matrix4x4 matrix = Matrix4x4.TRS(position, Quaternion.identity, scale);
        Graphics.DrawMeshNow(capsule, matrix);
    }

    public void SaveGeneration()
    {
        //simulation.SaveSimulationData(simulation.currentGeneration);
    }

    public void LoadGeneration()
    {
        //simulation.LoadSimulationData();
    }

    private void UpdateTownCenterResourcesText()
    {
        if (townCenterResourcesText == null || simulation == null)
            return;

        string text = string.Empty;

        for (int i = 0; i < simulation.townCenters.Count; i++)
        {
            TownCenter townCenter = simulation.townCenters[i];

            if (i > 0)
                text += "\n";

            text += $"T{i + 1}: G: {townCenter.Gold} W: {townCenter.Wood} F: {townCenter.Food}";
        }

        townCenterResourcesText.text = text;
    }

    private void DrawVoronoi(int diagram)
    {
        IReadOnlyDictionary<VoronoiCoordinate, VoronoiCoordinate> lookup;

        switch (diagram)
        {
            case 1:
                lookup = simulation.foodVoronoi;
                break;
            case 2:
                lookup = simulation.goldVoronoi;
                break;
            case 3:
                lookup = simulation.woodVoronoi;
                break;
            case 4:
                lookup = simulation.depletedWoodVoronoi;
                break;
            case 5:
                lookup = simulation.refugeVoronoi;
                break;
            default:
                return;
        }

        var regionMaterials = new List<Material>
        {
            plainsMaterial,
            lakeMaterial,
            mountainMaterial,
            desertMaterial,
            forestMaterial,
            depletedForestMaterial,
            goldMineMaterial,
            townCenterMaterial,
            villagerMaterial,
            caravanMaterial,
            builderMaterial,
            herbMaterial,
            happyHerbMaterial,
            carcassMaterial,
            carnMaterial
        };

        regionMaterials.RemoveAll(material => material == null);
        if (regionMaterials.Count == 0)
            return;

        var siteMaterials = new Dictionary<VoronoiCoordinate, Material>();

        foreach (KeyValuePair<VoronoiCoordinate, VoronoiCoordinate> cell in lookup)
        {
            if (!siteMaterials.TryGetValue(cell.Value, out Material material))
            {
                material = regionMaterials[siteMaterials.Count % regionMaterials.Count];
                siteMaterials.Add(cell.Value, material);
            }

            DrawSquare(
                GridToWorld(cell.Key.x, cell.Key.y),
                material,
                cellSize);
        }
    }
}



//Fitness NUNCA tiene que ser negativo. Poner guardias para llevarlo a 0
//Checkear que el RouletteSelection de hecho funcione bien (los fitness 0 tiene 0% de chance de ser seleccionados)
//Checkear que los elites sean bien seleccionados
//Checkear que el fitness de los agentes que comieron sea efectivamente el mas alto de la generacion