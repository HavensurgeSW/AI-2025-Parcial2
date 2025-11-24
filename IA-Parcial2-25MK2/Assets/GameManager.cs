using IA_Library_MK2;
using IA_Library_MK2.Entities;
using IA_Library_MK2.Grid;
using IA_Library_MK2.NN;
using MKUtil;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class GameManager : MonoBehaviour
{
    Simulation simulation;

    [SerializeField]Vector2Int gridSize = new Vector2Int(50, 50);
    [SerializeField]float cellSize = 1.0f;

    [SerializeField] int maxTurnsPerGen = 100;

    [SerializeField] Mesh cube;
    [SerializeField] Material herbMaterial;
    [SerializeField] Material happyHerbMaterial;
    [SerializeField] Material plantMaterial;
    [SerializeField] Material carnMaterial;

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
    

    bool run = false;


    private void Awake()
    {
        MKGrid grid = new MKGrid(ConvertToMKVec2(gridSize), cellSize);

        herbStateBrain = new BrainModel(7, new int[] {}, 3, herbBias, herbP);
        herbMoveBrain = new BrainModel(4, new int[] {3,3 }, 5,herbBias, herbP);
        herbEatBrain = new BrainModel(5, new int[] {1}, 5, herbBias, herbP);
        herbEscapeBrain = new BrainModel(4, new int[] {3,3}, 5, herbBias, herbP);

        carnStateBrain = new BrainModel(5, new int[] {}, 2, carnBias, carnP);
        carnMoveBrain = new BrainModel(4, new int[] {3,3}, 5, carnBias, carnP);
        carnEatBrain = new BrainModel(5, new int[] {2}, 2, carnBias, carnP);

        List<BrainModel> herbData = new List<BrainModel>();
        herbData.Add(herbStateBrain);
        herbData.Add(herbMoveBrain);
        herbData.Add(herbEscapeBrain);
        herbData.Add(herbEatBrain);

        List<BrainModel> carnData =  new List<BrainModel>();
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
            if(!plant.isDepleted)
                DrawSquare(new Vector3(plant.position.x, plant.position.y, 0), plantMaterial, 1);
        }

        foreach (Herbivore agent in simulation.herbivores)
        {
            if (agent.hasEaten)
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
            DrawSquare(new Vector3(agent.position.x, agent.position.y, 0), carnMaterial, 1);
        }
    }

    private void DrawSquare(Vector3 position, Material color, float squareSize)
    {
        color.SetPass(0);
        Matrix4x4 matrix =
            Matrix4x4.TRS(position, Quaternion.identity, new Vector3(squareSize, squareSize, squareSize));
        Graphics.DrawMeshNow(cube, matrix);
    }

    Vector2Int ConvertToUnityVec2(MKUtil.Vector2 vec) { 
        return new Vector2Int(vec.x, vec.y);
    }

    MKUtil.Vector2 ConvertToMKVec2(Vector2Int vec) {
        return new MKUtil.Vector2(vec.x, vec.y);
    }
}
