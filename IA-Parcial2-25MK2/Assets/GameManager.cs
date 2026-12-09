using IA_Library_MK2;
using IA_Library_MK2.Entities;
using IA_Library_MK2.Grid;
using IA_Library_MK2.NN;
using System.Collections.Generic;

using UnityEngine;


public class GameManager : MonoBehaviour
{
    Simulation simulation;

    [SerializeField] Vector2Int gridSize = new Vector2Int(100, 100);
    [SerializeField] float cellSize = 1.0f;

    [SerializeField] int maxTurnsPerGen = 100;

    [SerializeField] Mesh cube;
    [SerializeField] Mesh sphere;
    [SerializeField] Mesh capsule;
    [SerializeField] Material herbMaterial;
    [SerializeField] Material happyHerbMaterial;
    [SerializeField] Material carcassMaterial;
    [SerializeField] Material plantMaterial;
    [SerializeField] Material carnMaterial;
    [SerializeField] Material scavMaterial;

    [SerializeField] TMPro.TextMeshProUGUI generationText;
    [SerializeField] TMPro.TextMeshProUGUI turnText;

    BrainModel herbStateBrain;
    BrainModel herbMoveBrain;
    BrainModel herbEscapeBrain;
    BrainModel herbEatBrain;

    BrainModel carnStateBrain;
    BrainModel carnMoveBrain;
    BrainModel carnEatBrain;

    public float herbBias = 0f;
    public float herbP = 1.0f;

    public float carnBias = 0f;
    public float carnP = 1.0f;


    bool run = true;

    private void Awake()
    {
        Application.runInBackground = true;
        MKGrid grid = new MKGrid(ConvertToMKVec2(gridSize), cellSize);

        herbStateBrain = new BrainModel(7, new int[] { }, 3, herbBias, 0.5f);
        herbMoveBrain = new BrainModel(4, new int[] { 3, 3 }, 5, herbBias, herbP);
        herbEatBrain = new BrainModel(5, new int[] {5,5 }, 5, herbBias, herbP);
        herbEscapeBrain = new BrainModel(4, new int[] { 3, 3 }, 5, herbBias, herbP);

        carnStateBrain = new BrainModel(5, new int[] { }, 2, carnBias, carnP);
        carnMoveBrain = new BrainModel(4, new int[] { 3, 3 }, 5, carnBias, carnP);
        carnEatBrain = new BrainModel(5, new int[] { 2 }, 2, carnBias, carnP);


        List<BrainModel> herbData = new List<BrainModel>();
        herbData.Add(herbStateBrain);
        herbData.Add(herbMoveBrain);
        herbData.Add(herbEscapeBrain);
        herbData.Add(herbEatBrain);

        List<BrainModel> carnData = new List<BrainModel>();
        carnData.Add(carnStateBrain);
        carnData.Add(carnMoveBrain);
        carnData.Add(carnEatBrain);

        simulation = new Simulation(grid, maxTurnsPerGen, herbData, carnData);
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

    }

    private void OnRenderObject()
    {
        DrawEntities();
    }

    private void DrawEntities()
    {
        foreach (Plant plant in simulation.grid.plants)
        {
            if (!plant.isDepleted)
                DrawSquare(new Vector3(plant.position.x, plant.position.y, 0), plantMaterial, 1);
        }

        foreach (Herbivore agent in simulation.herbivores)
        {
            if (agent.canBeEatenByScav)
            {
                DrawSquare(new Vector3(agent.position.x, agent.position.y, 0), carcassMaterial, 1);
                continue;
            }            
            else if (agent.hasEaten)
            {
                DrawSquare(new Vector3(agent.position.x, agent.position.y, 0), happyHerbMaterial, 1);
            }
            else
            {
                DrawSquare(new Vector3(agent.position.x, agent.position.y, 0), herbMaterial, 1);
            }
        }

        foreach (Carnivore agent in simulation.carnivores)
        {
            DrawCapsule(new Vector3(agent.position.x, agent.position.y, 0), carnMaterial,
                new Vector3(1f, 0.5f, 1f));
        }
    }

    private void DrawSquare(Vector3 position, Material color, float squareSize)
    {
        color.SetPass(0);
        Matrix4x4 matrix =
            Matrix4x4.TRS(position, Quaternion.identity, new Vector3(squareSize, squareSize, squareSize));
        Graphics.DrawMeshNow(cube, matrix);
    }

    private void DrawSphere(Vector3 position, Material material, float radius)
    {
        material.SetPass(0);
        Matrix4x4 matrix = Matrix4x4.TRS(position, Quaternion.identity, new Vector3(radius, radius, radius));
        Graphics.DrawMeshNow(sphere, matrix);
    }

    private void DrawCapsule(Vector3 position, Material material, Vector3 scale)
    {
        material.SetPass(0);
        Matrix4x4 matrix = Matrix4x4.TRS(position, Quaternion.identity, scale);
        Graphics.DrawMeshNow(capsule, matrix);
    }


    MKUtil.Vector2 ConvertToMKVec2(Vector2Int vec)
    {
        return new MKUtil.Vector2(vec.x, vec.y);
    }

    public void SaveGeneration()
    {
        simulation.SaveSimulationData(simulation.currentGeneration);
    }

    public void LoadGeneration()
    {
        simulation.LoadSimulationData();
    }

    private void OnDrawGizmos()
    {
        if (gridSize.x <= 0 || gridSize.y <= 0 || cellSize <= 0f)
            return;

        Gizmos.color = Color.gray;

        for (int x = 0; x < gridSize.x; x++)
        {
            for (int y = 0; y < gridSize.y; y++)
            {
                Vector3 center = new Vector3(
                    (x ) * cellSize,
                    (y ) * cellSize,
                    0f);

                Gizmos.DrawWireCube(center, new Vector3(cellSize, cellSize, 0f));
            }
        }
    }
}



//Fitness NUNCA tiene que ser negativo. Poner guardias para llevarlo a 0
//Checkear que el RouletteSelection de hecho funcione bien (los fitness 0 tiene 0% de chance de ser seleccionados)
//Checkear que los elites sean bien seleccionados
//Checkear que el fitness de los agentes que comieron sea efectivamente el mas alto de la generacion