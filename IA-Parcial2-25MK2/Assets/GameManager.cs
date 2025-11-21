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
    [SerializeField] Material plantMaterial;

    [SerializeField] TMPro.TextMeshProUGUI generationText;
    [SerializeField] TMPro.TextMeshProUGUI turnText;

    BrainModel herbStateBrain;
    BrainModel herbMoveBrain;
    public float herbBias = 0f;
    public float herbP = 1.0f;

    bool run = false;


    private void Awake()
    {
        MKGrid grid = new MKGrid(ConvertToMKVec2(gridSize), cellSize);

        herbStateBrain = new BrainModel(4, new int[] {2}, 2, herbBias, herbP);
        herbMoveBrain = new BrainModel(4, new int[] {3,3 }, 5,herbBias, herbP);


        List<BrainModel> herbData = new List<BrainModel>();
        herbData.Add(herbStateBrain);
        herbData.Add(herbMoveBrain);

        simulation = new Simulation(grid, maxTurnsPerGen, herbData);  
    }

    private void Update()
    {
        if (Input.GetKey(KeyCode.Space))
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
            DrawSquare(new Vector3(plant.position.x, plant.position.y, 0), plantMaterial, 1);
        }

        foreach (Herbivore agent in simulation.herbivores)
        {
            if (agent.lives <= 0)
            {
               // DrawSquare(new Vector3(agent.position.x, agent.position.y, 0), deadHerbivoreMaterial, 1);
            }
            else
            {
                DrawSquare(new Vector3(agent.position.x, agent.position.y, 0), herbMaterial, 1);
            }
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
