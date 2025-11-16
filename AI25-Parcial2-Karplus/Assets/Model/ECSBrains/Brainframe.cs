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

    // Removed seed parameter — always use nondeterministic Random()
    public Brainframe(int inputCount, int[] hiddenLayerSizes, int outputCount, float biasValue = 1f, float sigmoidValue = 1f)
    {
        rnd = new System.Random();

        InputCount = inputCount;
        OutputCount = outputCount;
        HiddenLayerSizes = hiddenLayerSizes ?? Array.Empty<int>();

        bias = biasValue;
        p = sigmoidValue;

        EntityId = ECSManager.CreateEntity();

        // input layer (last column reserved for bias)
        float[,] inputWeights = new float[inputCount, inputCount];
        FillRandom(inputWeights);
        ECSManager.AddComponent<InputLayerComponent>(EntityId, new InputLayerComponent(new Layer(inputCount, inputWeights)));

        // filter out non-positive hidden sizes
        var positive = new System.Collections.Generic.List<int>();
        foreach (var s in HiddenLayerSizes) if (s > 0) positive.Add(s);

        // create hidden layers
        Layer[] hiddenLayers = new Layer[positive.Count];
        int prevSize = inputCount;
        int highest = 0;
        for (int i = 0; i < positive.Count; i++)
        {
            int neurons = positive[i];
            float[,] w = new float[neurons, prevSize];
            FillRandom(w);
            hiddenLayers[i] = new Layer(neurons, w);
            prevSize = Math.Max(1, neurons);
            if (neurons > highest) highest = neurons;
        }

        var hiddenComp = new HiddenLayerComponent(hiddenLayers);
        hiddenComp.SetHighestLayerSize();
        ECSManager.AddComponent<HiddenLayerComponent>(EntityId, hiddenComp);

        // ensure prevSize is at least 1 before building output weights
        prevSize = Math.Max(1, prevSize);
        float[,] outputWeights = new float[outputCount, prevSize];
        FillRandom(outputWeights);
        ECSManager.AddComponent<OutputLayerComponent>(EntityId, new OutputLayerComponent(new Layer(outputCount, outputWeights)));

        ECSManager.AddComponent<BiasComponent>(EntityId, new BiasComponent(biasValue));
        ECSManager.AddComponent<SigmoidComponent>(EntityId, new SigmoidComponent(sigmoidValue));

        // initial inputs
        float[] initialInputs = new float[inputCount];
        for (int i = 0; i < inputCount; i++) initialInputs[i] = (i == 0) ? 1f : 0f;
        ECSManager.AddComponent<InputComponent>(EntityId, new InputComponent(initialInputs, initialInputs.Length));

        // allocate output buffer at least as large as highest hidden layer (or input/output)
        int outSize = Math.Max(highest, Math.Max(inputCount, outputCount));
        ECSManager.AddComponent<OutputComponent>(EntityId, new OutputComponent(new float[outSize]));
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
        var ic = ECSManager.GetComponent<InputComponent>(EntityId);

        ic.inputs = inputs;
        ic.size = inputs?.Length ?? 0;            
    }

    // Read outputs computed by Brain_System
    public float[] GetOutputs()
    {      
         var oc = ECSManager.GetComponent<OutputComponent>(EntityId);
         return oc?.output;
    
    }

    // Enable or disable this brain (Brain_System will skip disabled brains)
    public void SetActive(bool active)
    {
    
        var ac = ECSManager.GetComponent<ActiveBrainComponent>(EntityId);
        if (ac != null) ac.Active = active;
     
    }

    
    public static void TickAll(float deltaTime)
    {
       
    }
}

public class BrainModel
{
    public int InputCount { get; }
    public int[] HiddenLayers { get; }
    public int OutputCount { get; }
    public float Bias { get; }
    public float Sigmoid { get; }


    public BrainModel(int inputCount, int[] hiddenLayers, int outputCount, float bias = 1f, float sigmoid = 1)
    {
        InputCount = inputCount;
        HiddenLayers = hiddenLayers ?? Array.Empty<int>();
        OutputCount = outputCount;
        Bias = bias;
        Sigmoid = sigmoid;
    }

    public Brainframe CreateBrain()
    {
        return new Brainframe(InputCount, HiddenLayers, OutputCount, Bias, Sigmoid);
    }
}