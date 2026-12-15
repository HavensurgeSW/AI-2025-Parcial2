using IA_Library_MK2;
using IA_Library_MK2.ECS;
using IA_Library_MK2.Entities;
using IA_Library_MK2.NN;
using MKFinal.Entities;
using MKFinal.Navigation;
using MKFinal.Navigation.Graph;
using MKFinal.Utils;
using MKFinal.World;
using System.Collections.Generic;
using UnityEngine;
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


    private Dictionary<VoronoiCoordinate, VoronoiCoordinate> builderVoronoi = new Dictionary<VoronoiCoordinate, VoronoiCoordinate>();
    [SerializeField, Range(1, 6)] private int voronoiDiagramToShow = 6;


    [SerializeField] private TMPro.TextMeshProUGUI generationText;
    [SerializeField] private TMPro.TextMeshProUGUI turnText;
    [SerializeField] private TMPro.TextMeshProUGUI town1ResourcesText;
    [SerializeField] private TMPro.TextMeshProUGUI town2ResourcesText;
    [SerializeField] private TMPro.TextMeshProUGUI town3ResourcesText;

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
        herbMoveBrain = new BrainModel(4, new int[] {8 }, 5, herbBias, herbP);
        herbEatBrain = new BrainModel(5, new int[] { 5, 5 }, 5, herbBias, herbP);
        herbEscapeBrain = new BrainModel(4, new int[] { 3, 3 }, 5, herbBias, herbP);

        carnStateBrain = new BrainModel(5, new int[] { }, 2, carnBias, carnP);
        carnMoveBrain = new BrainModel(4, new int[] { 8 }, 5, carnBias, carnP);
        carnEatBrain = new BrainModel(5, new int[] { 2 }, 1, carnBias, carnP);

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
        //ComputeBuilderVoronoi();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
            simulation.UpdateSimulation(MKFinal.Utils.Time.deltaTime);

        if (Input.GetKeyDown(KeyCode.R))
            run = !run;

        if (run)
            simulation.UpdateSimulation(MKFinal.Utils.Time.deltaTime);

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

    private void ComputeBuilderVoronoi()
    {
        System.Numerics.Vector2 dimensions = graph.GetGraphDimensions();
        VoronoiCoordinate mapSize =
            new VoronoiCoordinate((int)dimensions.X, (int)dimensions.Y);
        List<VoronoiCoordinate> builderSites = new List<VoronoiCoordinate>();

        foreach (Wonder wonder in simulation.wonders)
        {
            if (wonder == null || wonder.Footprint == null)
                continue;

            foreach (MapNode footprintNode in wonder.Footprint)
            {
                System.Numerics.Vector2 coordinate = footprintNode.GetCoordinate();
                builderSites.Add(
                    new VoronoiCoordinate((int)coordinate.X, (int)coordinate.Y));
                break;
            }
        }

        builderVoronoi = Voronoi.ComputeBuilderWeightedLookup(
            graph,
            builderSites,
            mapSize,
            true);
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
        if (simulation == null)
        {
            Debug.LogError("Cannot save brains before the simulation is initialized.");
            return;
        }

        SaveHerbivoreBrains();
        SaveCarnivoreBrains();
    }

    public void LoadGeneration()
    {
        if (simulation == null)
        {
            Debug.LogError("Cannot load brains before the simulation is initialized.");
            return;
        }

        string herbivorePath = System.IO.Path.Combine(
            Application.dataPath,
            "Resources",
            "brain-generation-500.json");

        string carnivorePath = System.IO.Path.Combine(
            Application.dataPath,
            "Resources",
            "carnivore-brain-generation-500.json");

        try
        {
            int herbivoreGeneration;
            List<NeuralNetwork> herbivoreBrains =
                SaveSystem.LoadNetworksFromJson(
                    herbivorePath,
                    out herbivoreGeneration);

            int carnivoreGeneration;
            List<NeuralNetwork> carnivoreBrains =
                SaveSystem.LoadNetworksFromJson(
                    carnivorePath,
                    out carnivoreGeneration);

            if (herbivoreGeneration != carnivoreGeneration)
            {
                throw new System.IO.InvalidDataException(
                    "Herbivore and carnivore brain files are from different generations.");
            }

            int expectedHerbivoreBrains = simulation.herbivores.Count * 4;
            if (herbivoreBrains.Count != expectedHerbivoreBrains)
            {
                throw new System.IO.InvalidDataException(
                    $"Expected {expectedHerbivoreBrains} herbivore brains, " +
                    $"but found {herbivoreBrains.Count}.");
            }

            int expectedCarnivoreBrains = simulation.carnivores.Count * 3;
            if (carnivoreBrains.Count != expectedCarnivoreBrains)
            {
                throw new System.IO.InvalidDataException(
                    $"Expected {expectedCarnivoreBrains} carnivore brains, " +
                    $"but found {carnivoreBrains.Count}.");
            }

            simulation.LoadCarnivoreBrains(carnivoreBrains);
            simulation.LoadHerbivoreBrains(herbivoreBrains);

            simulation.currentGeneration = herbivoreGeneration;
            simulation.currentTurn = 0;

            Debug.Log(
                $"Loaded herbivore and carnivore brains from generation " +
                $"{herbivoreGeneration}.");
        }
        catch (System.Exception exception)
        {
            Debug.LogError($"Failed to load brains: {exception.Message}");
        }
    }

    private void UpdateTownCenterResourcesText()
    {
        if (simulation == null)
            return;

        UpdateTownCenterResourcesText(0, town1ResourcesText);
        UpdateTownCenterResourcesText(1, town2ResourcesText);
        UpdateTownCenterResourcesText(2, town3ResourcesText);
    }

    private void UpdateTownCenterResourcesText(
        int townIndex,
        TMPro.TextMeshProUGUI text)
    {
        if (text == null)
            return;

        if (townIndex >= simulation.townCenters.Count)
        {
            text.text = $"T{townIndex + 1} Res:\nUnavailable";
            return;
        }

        TownCenter townCenter = simulation.townCenters[townIndex];
        text.text =
            $"T{townIndex + 1} Res:\n" +
            $"Gold: {townCenter.Gold}\n" +
            $"Wood: {townCenter.Wood}\n" +
            $"Food: {townCenter.Food}";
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
            case 6:
                lookup = builderVoronoi;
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

    public void SpawnTown1Villager() => SpawnVillagerForTown(0);
    public void SpawnTown2Villager() => SpawnVillagerForTown(1);
    public void SpawnTown3Villager() => SpawnVillagerForTown(2);

    public void SpawnTown1Builder() => SpawnBuilderForTown(0);
    public void SpawnTown2Builder() => SpawnBuilderForTown(1);
    public void SpawnTown3Builder() => SpawnBuilderForTown(2);

    public void SpawnTown1FoodCaravan() => SpawnCaravanForTown(0, ResourceKind.Food);
    public void SpawnTown1GoldCaravan() => SpawnCaravanForTown(0, ResourceKind.Gold);
    public void SpawnTown1WoodCaravan() => SpawnCaravanForTown(0, ResourceKind.Wood);

    public void SpawnTown2FoodCaravan() => SpawnCaravanForTown(1, ResourceKind.Food);
    public void SpawnTown2GoldCaravan() => SpawnCaravanForTown(1, ResourceKind.Gold);
    public void SpawnTown2WoodCaravan() => SpawnCaravanForTown(1, ResourceKind.Wood);

    public void SpawnTown3FoodCaravan() => SpawnCaravanForTown(2, ResourceKind.Food);
    public void SpawnTown3GoldCaravan() => SpawnCaravanForTown(2, ResourceKind.Gold);
    public void SpawnTown3WoodCaravan() => SpawnCaravanForTown(2, ResourceKind.Wood);

    private TownCenter GetTownCenter(int townIndex)
    {
        if (simulation == null ||
            townIndex < 0 ||
            townIndex >= simulation.townCenters.Count)
        {
            return null;
        }

        return simulation.townCenters[townIndex];
    }

    private void SpawnVillagerForTown(int townIndex)
    {
        TownCenter townCenter = GetTownCenter(townIndex);

        if (townCenter == null ||
            !townCenter.TryCreateUnit(
                TownUnitType.Villager,
                node =>
                {
                    Villager villager = new Villager(node.GetCoordinate(), 8, graph);
                    return TryAssignVillagerToResource(villager) ? villager : null;
                },
                out _))
        {
            Debug.LogWarning($"Could not spawn a villager for town {townIndex + 1}.");
        }
    }

    private bool TryAssignVillagerToResource(Villager villager)
    {
        var candidates = new List<(ResourceNode Resource, double DistanceSquared)>();
        var visitedResources = new HashSet<ResourceNode>();

        foreach (MapNode node in graph.nodes)
        {
            ResourceNode resource = node.ResourceNode;

            if (resource == null ||
                resource.IsDepleted ||
                !visitedResources.Add(resource))
            {
                continue;
            }

            System.Numerics.Vector2 coordinate = node.GetCoordinate();
            double deltaX = coordinate.X - villager.position.X;
            double deltaY = coordinate.Y - villager.position.Y;

            candidates.Add((
                resource,
                deltaX * deltaX + deltaY * deltaY));
        }

        candidates.Sort(
            (left, right) => left.DistanceSquared.CompareTo(right.DistanceSquared));

        foreach (var candidate in candidates)
        {
            if (villager.TryAssignResource(candidate.Resource))
                return true;
        }

        return false;
    }

    private void SpawnBuilderForTown(int townIndex)
    {
        TownCenter townCenter = GetTownCenter(townIndex);

        if (townCenter == null ||
            !townCenter.TryCreateUnit(
                TownUnitType.Constructor,
                node =>
                {
                    Builder builder = new Builder(node.GetCoordinate(), 6, graph);
                    return TryAssignBuilderToWonder(builder) ? builder : null;
                },
                out _))
        {
            Debug.LogWarning(
                $"Could not spawn a builder for town {townIndex + 1}. " +
                "Check the town's resources and available Wonder work spots.");
        }
    }

    private bool TryAssignBuilderToWonder(Builder builder)
    {
        foreach (Wonder wonder in simulation.wonders)
        {
            if (wonder == null || wonder.IsComplete)
                continue;

            foreach (MapNode workSpot in graph.nodes)
            {
                if (!workSpot.IsBlocked() &&
                    builder.AssignWonder(wonder, workSpot))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private void SpawnCaravanForTown(int townIndex, ResourceKind cargoKind)
    {
        TownCenter townCenter = GetTownCenter(townIndex);

        if (townCenter == null ||
            !townCenter.TryCreateUnit(
                TownUnitType.Caravan,
                node =>
                {
                    Caravan caravan = new Caravan(node.GetCoordinate(), 4, graph, cargoKind);
                    return TryAssignCaravanToResource(caravan) ? caravan : null;
                },
                out _))
        {
            Debug.LogWarning(
                $"Could not spawn a {cargoKind} caravan for town {townIndex + 1}. " +
                "Check the town's resources, spawn space, and available resource nodes.");
        }
    }

    private bool TryAssignCaravanToResource(Caravan caravan)
    {
        foreach (MapNode node in graph.nodes)
        {
            ResourceNode resource = node.ResourceNode;

            if (resource == null ||
                resource.Kind != caravan.CargoKind ||
                resource.IsDepleted)
            {
                continue;
            }

            bool claimed = caravan.CargoKind == ResourceKind.Food
                ? caravan.TryClaimFoodNode(resource)
                : caravan.TryClaimResourceNode(resource);

            if (!claimed)
                continue;

            caravan.SetTargetPosition(node);
            return true;
        }

        return false;
    }

    public void SaveHerbivoreBrains()
    {
        if (simulation == null)
        {
            Debug.LogError("Cannot save brains before the simulation is initialized.");
            return;
        }

        if (simulation.herbivores.Count == 0)
        {
            Debug.LogError("Could not save: there are no herbivores.");
            return;
        }

        string savePath = System.IO.Path.Combine(
            Application.dataPath,
            "Resources",
            "brain-generation-500.json");

        try
        {
            List<NeuralNetwork> herbivoreBrains = new List<NeuralNetwork>();

            foreach (Herbivore herbivore in simulation.herbivores)
            {
                herbivoreBrains.Add(herbivore.stateBrain);
                herbivoreBrains.Add(herbivore.moveFoodBrain);
                herbivoreBrains.Add(herbivore.eatBrain);
                herbivoreBrains.Add(herbivore.moveToEscapeBrain);
            }

            SaveSystem.SaveToJson(
                savePath,
                herbivoreBrains,
                simulation.currentGeneration);

            Debug.Log($"Saved herbivore brains to: {savePath}");
        }
        catch (System.Exception exception)
        {
            Debug.LogError($"Failed to save brains: {exception.Message}");
        }
    }

    public void SaveCarnivoreBrains()
    {

        string savePath = System.IO.Path.Combine(
            Application.dataPath,
            "Resources",
            "carnivore-brain-generation-500.json");

        try
        {
            List<NeuralNetwork> carnivoreBrains = new List<NeuralNetwork>();

            foreach (Carnivore carnivore in simulation.carnivores)
            {
                carnivoreBrains.Add(carnivore.stateBrain);
                carnivoreBrains.Add(carnivore.moveBrain);
                carnivoreBrains.Add(carnivore.eatBrain);
            }

            SaveSystem.SaveToJson(
                savePath,
                carnivoreBrains,
                simulation.currentGeneration);

            Debug.Log($"Saved carnivore brains to: {savePath}");
        }
        catch (System.Exception exception)
        {
            Debug.LogError($"Failed to save carnivore brains: {exception.Message}");
        }
    }
}



//Fitness NUNCA tiene que ser negativo. Poner guardias para llevarlo a 0
//Checkear que el RouletteSelection de hecho funcione bien (los fitness 0 tiene 0% de chance de ser seleccionados)
//Checkear que los elites sean bien seleccionados
//Checkear que el fitness de los agentes que comieron sea efectivamente el mas alto de la generacion