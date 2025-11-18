using UnityEngine;

using IA_Library_MK2.Grid;
using IA_Library_MK2.NN;
using IA_Library_MK2;
using MKUtil;
using System.Collections.Generic;

public class GameManager : MonoBehaviour
{
    Simulation simulation;

    [SerializeField]Vector2Int gridSize = new Vector2Int(50, 50);
    [SerializeField]float cellSize = 1.0f;

    [SerializeField] int maxTurnsPerGen = 50;

    BrainModel herbStateBrain;
    BrainModel herbMoveBrain;
    public float herbBias = 0.5f;
    public float herbP = 0.5f;


    private void Awake()
    {
        MKGrid grid = new MKGrid(ConvertToMKVec2(gridSize), cellSize);

        herbMoveBrain = new BrainModel(4, new int[] { }, 2,herbBias, herbP);

        List<BrainModel> herbData = new List<BrainModel>();
        herbData.Add(herbStateBrain);
        herbData.Add(herbMoveBrain);

        simulation = new Simulation(grid, maxTurnsPerGen, herbData);  
    }

    private void Update()
    {
        
    }

    Vector2Int ConvertToUnityVec2(MKUtil.Vector2 vec) { 
        return new Vector2Int(vec.x, vec.y);
    }

    MKUtil.Vector2 ConvertToMKVec2(Vector2Int vec) {
        return new MKUtil.Vector2(vec.x, vec.y);
    }
}
