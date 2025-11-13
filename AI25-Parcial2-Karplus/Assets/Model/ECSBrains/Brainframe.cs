using System;

public class Brainframe
{
    public uint EntityId { get; private set; }
    public int InputCount { get; }
    public int OutputCount { get; }
    public int[] HiddenLayerSizes { get; }

    // exposed so states can read the sigmoid param as `brain.p`
    public float bias;
    public float p;

    private System.Random rnd;

    public Brainframe(int inputCount, int[] hiddenLayerSizes, int outputCount, float biasValue = 1f, float sigmoidValue = 1f, int? seed = null)
    {
        // DO NOT re-initialize the ECS here. ECS should be initialized once by SimulationManager / GameManager.
        // ECSManager.Init();

        rnd = seed.HasValue ? new System.Random(seed.Value) : new System.Random();

        InputCount = inputCount;
        OutputCount = outputCount;
        HiddenLayerSizes = hiddenLayerSizes ?? Array.Empty<int>();

        bias = biasValue;
        p = sigmoidValue;

        // Create entity and wiring of layers/components (mirrors ECSBootstrap.Start)
        EntityId = ECSManager.CreateEntity();

        // Input layer: [inputCount, inputCount]
        float[,] inputWeights = new float[inputCount, inputCount];
        FillRandom(inputWeights);
        var inputLayer = new Layer(inputCount, inputWeights);
        ECSManager.AddComponent<InputLayerComponent>(EntityId, new InputLayerComponent(inputLayer));

        // Filter out non-positive hidden sizes so we don't create zero-width layers that break the network.
        var positiveHiddenSizes = new System.Collections.Generic.List<int>();
        foreach (var s in HiddenLayerSizes)
        {
            if (s > 0) positiveHiddenSizes.Add(s);
        }

        // Hidden layers: each weights array [neurons, prevSize]
        Layer[] hiddenLayers = new Layer[positiveHiddenSizes.Count];
        int prevSize = inputCount;
        int highest = 0;
        for (int h = 0; h < positiveHiddenSizes.Count; h++)
        {
            int neurons = positiveHiddenSizes[h];
            float[,] w = new float[neurons, prevSize];
            FillRandom(w);
            hiddenLayers[h] = new Layer(neurons, w);
            prevSize = neurons;
            if (neurons > highest) highest = neurons;
        }

        var hiddenComp = new HiddenLayerComponent(hiddenLayers);
        hiddenComp.SetHighestLayerSize();
        ECSManager.AddComponent<HiddenLayerComponent>(EntityId, hiddenComp);

        // Output layer: [outputCount, prevSize]
        // prevSize will be inputCount if there are no hidden layers (correct)
        if (prevSize <= 0)
        {
            // Defensive: ensure output layer has at least one input column (fall back to inputCount)
            prevSize = Math.Max(1, inputCount);
        }

        float[,] outputWeights = new float[outputCount, prevSize];
        FillRandom(outputWeights);
        var outputLayer = new Layer(outputCount, outputWeights);
        ECSManager.AddComponent<OutputLayerComponent>(EntityId, new OutputLayerComponent(outputLayer));

        ECSManager.AddComponent<BiasComponent>(EntityId, new BiasComponent(biasValue));
        ECSManager.AddComponent<SigmoidComponent>(EntityId, new SigmoidComponent(sigmoidValue));

        // Initial inputs
        float[] initialInputs = new float[inputCount];
        for (int i = 0; i < inputCount; i++) initialInputs[i] = (i == 0) ? 1f : 0f;
        ECSManager.AddComponent<InputComponent>(EntityId, new InputComponent(initialInputs, initialInputs.Length));

        // Initial output buffer: allocate at least highest hidden size (Brain_System will resize as needed)
        int outSize = Math.Max(highest, Math.Max(inputCount, outputCount));
        ECSManager.AddComponent<OutputComponent>(EntityId, new OutputComponent(new float[outSize]));

        // Add active flag component (default enabled)
        ECSManager.AddComponent<ActiveBrainComponent>(EntityId, new ActiveBrainComponent(true));
    }

    private void FillRandom(float[,] arr)
    {
        for (int i = 0; i < arr.GetLength(0); i++)
            for (int j = 0; j < arr.GetLength(1); j++)
                arr[i, j] = (float)(rnd.NextDouble() * 2.0 - 1.0);
    }

    // Set input vector for this brain
    public void SetInputs(float[] inputs)
    {
        try
        {
            var ic = ECSManager.GetComponent<InputComponent>(EntityId);
            if (ic != null)
            {
                ic.inputs = inputs;
                ic.size = inputs?.Length ?? 0;
            }
        }
        catch (Exception)   
        {
            // intentionally silent; caller should ensure ECS components exist
        }
    }

    // Read outputs computed by Brain_System
    public float[] GetOutputs()
    {
        try
        {
            var oc = ECSManager.GetComponent<OutputComponent>(EntityId);
            return oc?.output;
        }
        catch (Exception)
        {
            return null;
        }
    }

    // Enable or disable this brain (Brain_System will skip disabled brains)
    public void SetActive(bool active)
    {
        try
        {
            var ac = ECSManager.GetComponent<ActiveBrainComponent>(EntityId);
            if (ac != null) ac.Active = active;
        }
        catch (Exception)
        {
        }
    }

    // Convenience static wrapper to advance ECS systems (call once per frame)
    public static void TickAll(float deltaTime)
    {
        //ECSManager.Tick(deltaTime);
    }
}