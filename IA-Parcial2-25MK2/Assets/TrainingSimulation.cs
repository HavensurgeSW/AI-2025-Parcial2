using System.Collections.Generic;
using IA_Library_MK2;
using IA_Library_MK2.Entities;
using IA_Library_MK2.NN;
using MKFinal.Utils;
using MKFinal.Navigation.Graph;
using MKFinal.World;
using UnityEngine;

public class TrainingSimulation : MonoBehaviour
{
    [SerializeField, Min(1)] private int maxTurnsPerGeneration = 50;
    [SerializeField, Min(1)] private int herbivorePopulation = 1;
    [SerializeField, Min(1)] private int lionPopulation = 30;
    [SerializeField, Min(1)] private int simulationStepsPerFrame = 10;
    [SerializeField, Min(1)] private int logEveryGenerations = 10;

    [SerializeField] private Mesh cube;
    [SerializeField] private Mesh capsule;

    [SerializeField] private Material plainsMaterial;
    [SerializeField] private Material lakeMaterial;
    [SerializeField] private Material mountainMaterial;
    [SerializeField] private Material desertMaterial;
    [SerializeField] private Material forestMaterial;
    [SerializeField] private Material depletedForestMaterial;
    [SerializeField] private Material goldMineMaterial;

    [SerializeField] private Material herbMaterial;
    [SerializeField] private Material happyHerbMaterial;
    [SerializeField] private Material carcassMaterial;
    [SerializeField] private Material carnMaterial;

    [SerializeField] private TMPro.TextMeshProUGUI generationText;
    [SerializeField] private TMPro.TextMeshProUGUI turnText;

    [SerializeField, Min(0.01f)] private float cellSize = 1f;

    private Simulation simulation;
    private Graph<MapNode> graph;
    private bool isRunning = true;
    private int lastLoggedGeneration;
    private bool savedGeneration500;

    [SerializeField, Min(0)] private int herbivoreMovementFreezeGenerations = 0;

    private void Awake()
    {
        Application.runInBackground = true;

        graph = Graph<MapNode>.BuildPlainsMap();

        float herbBias = 1.0f;
        float herbP = 1f;
        float carnBias = 0f;
        float carnP = 1f;

        BrainModel herbStateBrain =
            new BrainModel(7, new int[] { }, 3, herbBias, 0.5f);
        BrainModel herbMoveBrain =
            new BrainModel(4, new int[] { 8 }, 5, herbBias, herbP);
        BrainModel herbEscapeBrain =
            new BrainModel(4, new int[] { 3, 3 }, 5, herbBias, herbP);
        BrainModel herbEatBrain =
            new BrainModel(5, new int[] { 5, 5 }, 5, herbBias, herbP);

        BrainModel carnStateBrain =
            new BrainModel(5, new int[] { }, 1, carnBias, carnP);
        BrainModel carnMoveBrain =
            new BrainModel(4, new int[] { 8 }, 5, carnBias, carnP);
        BrainModel carnEatBrain =
            new BrainModel(4, new int[] { 2 }, 1, carnBias, carnP);

        List<BrainModel> herbModels = new List<BrainModel>
        {
            herbStateBrain,
            herbMoveBrain,
            herbEscapeBrain,
            herbEatBrain
        };

        List<BrainModel> carnModels = new List<BrainModel>
        {
            carnStateBrain,
            carnMoveBrain,
            carnEatBrain
        };

        simulation = new Simulation(
            graph,
            maxTurnsPerGeneration,
            herbModels,
            carnModels,
            trainingOnly: true,
            herbivoreCount: herbivorePopulation,
            carnivoreCount: lionPopulation
            );

        lastLoggedGeneration = simulation.currentGeneration;
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Space))
            isRunning = !isRunning;

        if (!isRunning || simulation == null)
            return;

        for (int step = 0; step < simulationStepsPerFrame; step++)
        {
            simulation.UpdateSimulation(MKFinal.Utils.Time.deltaTime);

            if (!savedGeneration500 && simulation.currentGeneration > 500)
            {
                savedGeneration500 = true;
                SaveHerbivoreBrains();
                SaveCarnivoreBrains();
            }
        }


        generationText.text = $"Generation: {simulation.currentGeneration}";
        turnText.text = $"Turn: {simulation.currentTurn}/{maxTurnsPerGeneration}";

        if (simulation.currentGeneration != lastLoggedGeneration &&
            simulation.currentGeneration % logEveryGenerations == 0)
        {
            Debug.Log(
                $"Training generation {simulation.currentGeneration}. " +
                $"Herbivore fitness: {simulation.averageHerbFitness:F2}; " +
                $"lion fitness: {simulation.averageCarnFitness:F2}");

            lastLoggedGeneration = simulation.currentGeneration;
        }
    }

    private void OnRenderObject()
    {
        if (simulation == null || graph == null)
            return;

        DrawEntities();
    }

    private void DrawEntities()
    {
        foreach (MapNode node in simulation.trainingWoodNodes)
        {
            ResourceNode resource = node.ResourceNode;
            if (resource == null || !resource.IsDepleted)
                continue;

            System.Numerics.Vector2 coordinate = node.GetCoordinate();
            Vector3 position = GridToWorld(coordinate.X, coordinate.Y);
            position.z -= 1f;

            DrawSquare(
                position,
                depletedForestMaterial,
                cellSize * 0.75f);
        }

        foreach (Herbivore agent in simulation.herbivores)
        {
            Vector3 position = GridToWorld(agent.position.x, agent.position.y);

            if (agent.canBeEatenByScav)
                DrawSquare(position, carcassMaterial, cellSize);
            else if (agent.hasEaten)
                DrawSquare(position, happyHerbMaterial, cellSize);
            else
                DrawSquare(position, herbMaterial, cellSize);
        }

        foreach (Carnivore agent in simulation.carnivores)
        {
            Vector3 position = GridToWorld(agent.position.x, agent.position.y);
            position.z -= 1f;

            DrawCapsule(
                position,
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

    public void LoadSavedHerbivoreBrains()
    {
        if (simulation == null)
        {
            Debug.LogError("Cannot load brains before the simulation is initialized.");
            return;
        }

        string savePath = System.IO.Path.Combine(
            Application.dataPath,
            "Resources",
            "brain-generation-500.json");

        try
        {
            int loadedGeneration;
            List<NeuralNetwork> loadedBrains =
                SaveSystem.LoadNetworksFromJson(savePath, out loadedGeneration);

            simulation.LoadHerbivoreBrains(loadedBrains);
            simulation.currentGeneration = loadedGeneration;
            simulation.currentTurn = 0;
            lastLoggedGeneration = loadedGeneration;
            savedGeneration500 = true;

            Debug.Log($"Loaded herbivore brains from generation {loadedGeneration}.");
        }
        catch (System.Exception exception)
        {
            Debug.LogError($"Failed to load herbivore brains: {exception.Message}");
        }
    }

    public void LoadCarnivoreBrains() 
    {
        string savePath = System.IO.Path.Combine(
            Application.dataPath,
            "Resources",
            "brain-generation-500.json");

        try
        {
            int loadedGeneration;
            List<NeuralNetwork> loadedBrains =
                SaveSystem.LoadNetworksFromJson(savePath, out loadedGeneration);

            simulation.LoadCarnivoreBrains(loadedBrains);
            simulation.currentGeneration = loadedGeneration;
            simulation.currentTurn = 0;
            lastLoggedGeneration = loadedGeneration;
            savedGeneration500 = true;

            Debug.Log($"Loaded herbivore brains from generation {loadedGeneration}.");
        }
        catch (System.Exception exception)
        {
            Debug.LogError($"Failed to load herbivore brains: {exception.Message}");
        }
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

    public void Hello()
    {
        Debug.Log("Hello from TrainingSimulation!");
    }
}