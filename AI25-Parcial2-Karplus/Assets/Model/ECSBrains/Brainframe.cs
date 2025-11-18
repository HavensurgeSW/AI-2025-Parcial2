using System;
using System.Collections.Generic;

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

    public Brainframe(int inputCount, int[] hiddenLayerSizes, int outputCount, float biasValue = 1f, float sigmoidValue = 1f)
    {
        rnd = new System.Random();

        InputCount = inputCount;
        OutputCount = outputCount;
        HiddenLayerSizes = hiddenLayerSizes ?? Array.Empty<int>();

        bias = biasValue;
        p = sigmoidValue;

        EntityId = ECSManager.CreateEntity();

        // input layer (last column reserved for bias) -> allocate one extra column for bias
        float[,] inputWeights = new float[inputCount, inputCount + 1];
        FillRandom(inputWeights);
        ECSManager.AddComponent<InputLayerComponent>(EntityId, new InputLayerComponent(new Layer(inputCount, inputWeights)));

        // filter out non-positive hidden sizes
        var positive = new System.Collections.Generic.List<int>();
        foreach (var s in HiddenLayerSizes) if (s > 0) positive.Add(s);

        // create hidden layers
        Layer[] hiddenLayers = new Layer[positive.Count];
        int prevSize = inputCount; // number of outputs from previous layer (no bias)
        int highest = 0;
        for (int i = 0; i < positive.Count; i++)
        {
            int neurons = positive[i];
            // neurons rows, prevSize inputs + 1 bias column
            float[,] w = new float[neurons, prevSize + 1];
            FillRandom(w);
            hiddenLayers[i] = new Layer(neurons, w);
            prevSize = neurons;
            if (neurons > highest) highest = neurons;
        }

        var hiddenComp = new HiddenLayerComponent(hiddenLayers);
        hiddenComp.SetHighestLayerSize();
        ECSManager.AddComponent<HiddenLayerComponent>(EntityId, hiddenComp);

        // ensure prevSize is at least 1 before building output weights
        prevSize = Math.Max(1, prevSize);
        // output weights: outputCount rows, prevSize inputs + 1 bias column
        float[,] outputWeights = new float[outputCount, prevSize + 1];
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

    // Destroy this brain and its ECS entity
    public void Destroy()
    {
        try
        {
            // disable first to avoid systems working on it during teardown
            SetActive(false);

                .DestroyEntity(EntityId);
            EntityId = 0;
        }
        catch (Exception)
        {
            // silent - caller can handle logging if needed
        }
    }

    public static void TickAll(float deltaTime)
    {
    }

    // --- Genome export / import helpers for GA integration ---

    // Flatten all weight matrices (input, hidden..., output) into a single float[].
    public float[] ToGenome()
    {
        var parts = new System.Collections.Generic.List<float>();

        var inComp = ECSManager.GetComponent<InputLayerComponent>(EntityId);
        if (inComp?.layer?.weights != null)
        {
            var w = inComp.layer.weights;
            AppendMatrix(w, parts);
        }

        var hidComp = ECSManager.GetComponent<HiddenLayerComponent>(EntityId);
        if (hidComp?.hiddenLayers != null)
        {
            foreach (var hl in hidComp.hiddenLayers)
            {
                if (hl?.weights != null) AppendMatrix(hl.weights, parts);
            }
        }

        var outComp = ECSManager.GetComponent<OutputLayerComponent>(EntityId);
        if (outComp?.layer?.weights != null)
        {
            var w = outComp.layer.weights;
            AppendMatrix(w, parts);
        }

        return parts.ToArray();
    }

    // Create a Brainframe from a BrainModel and a flattened genome (weights).
    // This constructs a new Brainframe then overwrites its weights with the provided genome.
    public static Brainframe FromGenome(BrainModel model, float[] genome)
    {
        if (model == null) throw new ArgumentNullException(nameof(model));
        if (genome == null) throw new ArgumentNullException(nameof(genome));

        var bf = new Brainframe(model.InputCount, model.HiddenLayers, model.OutputCount, model.Bias, model.Sigmoid);
        bf.SetWeightsFromGenome(genome);
        return bf;
    }

    private void SetWeightsFromGenome(float[] genome)
    {
        int idx = 0;

        var inComp = ECSManager.GetComponent<InputLayerComponent>(EntityId);
        if (inComp?.layer?.weights != null)
        {
            var w = inComp.layer.weights;
            idx = FillMatrixFromGenome(w, genome, idx);
        }

        var hidComp = ECSManager.GetComponent<HiddenLayerComponent>(EntityId);
        if (hidComp?.hiddenLayers != null)
        {
            for (int h = 0; h < hidComp.hiddenLayers.Length; h++)
            {
                var hw = hidComp.hiddenLayers[h].weights;
                idx = FillMatrixFromGenome(hw, genome, idx);
            }
        }

        var outComp = ECSManager.GetComponent<OutputLayerComponent>(EntityId);
        if (outComp?.layer?.weights != null)
        {
            var ow = outComp.layer.weights;
            idx = FillMatrixFromGenome(ow, genome, idx);
        }

        if (idx != genome.Length)
        {
            // mismatch; ignore excess or missing quietly (keeps runtime safe)
        }
    }

    private void AppendMatrix(float[,] w, List<float> parts)
    {
        for (int i = 0; i < w.GetLength(0); i++)
            for (int j = 0; j < w.GetLength(1); j++)
                parts.Add(w[i, j]);
    }

    private int FillMatrixFromGenome(float[,] w, float[] genome, int startIdx)
    {
        int rows = w.GetLength(0);
        int cols = w.GetLength(1);
        for (int i = 0; i < rows; i++)
            for (int j = 0; j < cols; j++)
            {
                if (startIdx < genome.Length)
                    w[i, j] = genome[startIdx++];
                else
                    w[i, j] = (float)(rnd.NextDouble() * 2.0 - 1.0); // fallback random if genome too short
            }
        return startIdx;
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