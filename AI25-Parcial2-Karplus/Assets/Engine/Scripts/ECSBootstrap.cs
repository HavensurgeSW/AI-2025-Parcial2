using System;
using UnityEngine;

public class ECSBootstrap : MonoBehaviour
{
    [Header("Network shape")]
    public int inputCount = 3;
    public int[] hiddenLayerSizes = new int[] { 3 };
    public int outputCount = 2;

    [Header("Modifiers")]
    public float biasValue = 1f;
    public float sigmoidValue = 1f;

    [Header("Debug")]
    public bool logEachFrame = true;

    private uint entityId;
    private System.Random rnd = new System.Random(123);

    void Start()
    {
        ECSManager.Init();

        entityId = ECSManager.CreateEntity();

        // Input layer: neuronCount = inputCount, columns = inputCount
        float[,] inputWeights = new float[inputCount, inputCount];
        FillRandom(inputWeights);
        var inputLayer = new Layer(inputCount, inputWeights);
        ECSManager.AddComponent<InputLayerComponent>(entityId, new InputLayerComponent(inputLayer));
        ECSManager.AddComponent<ActiveBrainComponent>(entityId, new ActiveBrainComponent(true));

        // Hidden layers: each weights array [neurons, prevSize]
        Layer[] hiddenLayers = new Layer[hiddenLayerSizes.Length];
        int prevSize = inputCount;
        int highest = 0;
        for (int h = 0; h < hiddenLayerSizes.Length; h++)
        {
            int neurons = hiddenLayerSizes[h];
            float[,] w = new float[neurons, prevSize];
            FillRandom(w);
            hiddenLayers[h] = new Layer(neurons, w);
            prevSize = neurons;
            if (neurons > highest) highest = neurons;
        }

        var hiddenComp = new HiddenLayerComponent(hiddenLayers);
        hiddenComp.SetHighestLayerSize();
        //hiddenComp.HiggestLayerSize = highest;
        ECSManager.AddComponent<HiddenLayerComponent>(entityId, hiddenComp);

        // Output layer: [outputCount, prevSize]
        float[,] outputWeights = new float[outputCount, prevSize];
        FillRandom(outputWeights);
        var outputLayer = new Layer(outputCount, outputWeights);
        ECSManager.AddComponent<OutputLayerComponent>(entityId, new OutputLayerComponent(outputLayer));

        ECSManager.AddComponent<BiasComponent>(entityId, new BiasComponent(biasValue));
        ECSManager.AddComponent<SigmoidComponent>(entityId, new SigmoidComponent(sigmoidValue));

        // Initial inputs
        float[] initialInputs = new float[inputCount];
        for (int i = 0; i < inputCount; i++) initialInputs[i] = (i == 0) ? 1f : 0f;
        ECSManager.AddComponent<InputComponent>(entityId, new InputComponent(initialInputs, initialInputs.Length));

        // Initial output buffer: allocate at least highest hidden size (Brain_System will resize as needed)
        int outSize = Math.Max(highest, Math.Max(inputCount, outputCount));
        ECSManager.AddComponent<OutputComponent>(entityId, new OutputComponent(new float[outSize]));

        Debug.Log($"[ECSBootstrap] Entity {entityId} created (in={inputCount}, hidden=[{string.Join(",", hiddenLayerSizes)}], out={outputCount})");
    }

    void Update()
    {
        ECSManager.Tick(Time.deltaTime);

        if (!logEachFrame) return;

        try
        {
            var outComp = ECSManager.GetComponent<OutputComponent>(entityId);
            var inComp = ECSManager.GetComponent<InputComponent>(entityId);
            string outStr = outComp.output != null ? string.Join(", ", outComp.output) : "null";
            string inStr = inComp.inputs != null ? string.Join(", ", inComp.inputs) : "null";
            Debug.Log($"[ECSBootstrap] Entity {entityId} inputs=[{inStr}] outputs=[{outStr}]");
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[ECSBootstrap] Read error: {ex.Message}");
        }
    }

    private void FillRandom(float[,] arr)
    {
        for (int i = 0; i < arr.GetLength(0); i++)
            for (int j = 0; j < arr.GetLength(1); j++)
                arr[i, j] = (float)(rnd.NextDouble() * 2.0 - 1.0);
    }
}