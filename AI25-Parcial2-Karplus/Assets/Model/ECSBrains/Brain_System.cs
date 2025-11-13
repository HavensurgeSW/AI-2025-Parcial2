using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public class Brain_System : ECSSystem
{
    private ParallelOptions parallelOptions;

    private IDictionary<uint, InputLayerComponent> inputLayerComponent;
    private IDictionary<uint, HiddenLayerComponent> hiddenLayerComponent;
    private IDictionary<uint, OutputLayerComponent> outputLayerComponent;

    private IDictionary<uint, BiasComponent> biasComponent;
    private IDictionary<uint, SigmoidComponent> sigmoidComponent;

    private IDictionary<uint, OutputComponent> outputComponent;
    private IDictionary<uint, InputComponent> inputComponent;

    // new dictionary for active flag
    private IDictionary<uint, ActiveBrainComponent> activeBrainComponent;

    private IEnumerable<uint> activeEntities;

    public override void Initialize()
    {
        parallelOptions = new ParallelOptions { MaxDegreeOfParallelism = 32 };
    }
    protected override void PreExecute(float deltaTime)
    {
        inputLayerComponent ??= ECSManager.GetComponents<InputLayerComponent>();
        hiddenLayerComponent ??= ECSManager.GetComponents<HiddenLayerComponent>();
        outputLayerComponent ??= ECSManager.GetComponents<OutputLayerComponent>();

        biasComponent ??= ECSManager.GetComponents<BiasComponent>();
        sigmoidComponent ??= ECSManager.GetComponents<SigmoidComponent>();

        outputComponent ??= ECSManager.GetComponents<OutputComponent>();
        inputComponent ??= ECSManager.GetComponents<InputComponent>();

        // get active flag components
        activeBrainComponent ??= ECSManager.GetComponents<ActiveBrainComponent>();

        // include ActiveBrainComponent in the entity query so we only consider entities that have the flag
        activeEntities ??= ECSManager.GetEntitiesWithComponentTypes(
            typeof(InputLayerComponent),
            typeof(HiddenLayerComponent),
            typeof(OutputLayerComponent),
            typeof(BiasComponent),
            typeof(SigmoidComponent),
            typeof(OutputComponent),
            typeof(InputComponent),
            typeof(ActiveBrainComponent)
        );
    }

    protected override void Execute(float deltaTime)
    {
        Parallel.ForEach(activeEntities, parallelOptions, entity =>
        {
            // skip disabled brains
            if (!activeBrainComponent[entity].Active) return;

            // compute first layer
            outputComponent[entity].output = inputComponent[entity].inputs;
            outputComponent[entity].output = FirstLayerSynapsis(entity, inputComponent[entity].inputs);
            inputComponent[entity].size = outputComponent[entity].output.Length;
            inputComponent[entity].inputs = outputComponent[entity].output;

            // prepare output buffer sized to largest hidden layer
            outputComponent[entity].output = new float[hiddenLayerComponent[entity].HiggestLayerSize];

            for (int layer = 0; layer < hiddenLayerComponent[entity].hiddenLayers.Length; layer++)
            {
                LayerSynapsis(entity, inputComponent[entity].inputs, layer, ref inputComponent[entity].size);
                inputComponent[entity].inputs = outputComponent[entity].output;
            }

            outputComponent[entity].output = OutputLayerSynapsis(entity, inputComponent[entity].inputs,
                ref inputComponent[entity].size);
        });
    }

    protected override void PostExecute(float deltaTime)
    {
        if (activeEntities == null) return;

        foreach (var entity in activeEntities)
        {
            if (!outputComponent.ContainsKey(entity) || !inputComponent.ContainsKey(entity))
                continue;

            var outArr = outputComponent[entity].output;
            var inArr = inputComponent[entity].inputs;
            var size = inputComponent[entity].size;

            string outStr = outArr != null ? string.Join(", ", outArr) : "null";
            string inStr = inArr != null ? string.Join(", ", inArr) : "null";

            Debug.Log($"[Brain_System] Entity {entity} - size={size} inputs=[{inStr}] outputs=[{outStr}]");
        }
    }

    private float[] FirstLayerSynapsis(uint entity, float[] inputs)
    {
        // Use neuron count from input layer (weights rows) to iterate safely
        var layer = inputLayerComponent[entity].layer;
        int neuronCount = (layer.weights != null) ? layer.weights.GetLength(0) : 0;
        if (neuronCount <= 0) return outputComponent[entity].output;

        Array.Resize(ref outputComponent[entity].output, neuronCount);

        Parallel.For(0, neuronCount, parallelOptions, neuron =>
        {
            outputComponent[entity].output[neuron] = FirstNeuronSynapsis(entity, neuron, inputs);
        });

        return outputComponent[entity].output;
    }

    private float[] LayerSynapsis(uint entity, float[] inputs, int layerIndex, ref int size)
    {
        int neuronCount = hiddenLayerComponent[entity].hiddenLayers[layerIndex].weights.GetLength(0);
        Array.Resize(ref outputComponent[entity].output, neuronCount);

        Parallel.For(0, neuronCount, parallelOptions,
            neuron => { outputComponent[entity].output[neuron] = NeuronSynapsis(entity, neuron, inputs, layerIndex); });

        size = neuronCount;
        return outputComponent[entity].output;
    }

    private float[] OutputLayerSynapsis(uint entity, float[] inputs, ref int size)
    {
        int neuronCount = outputLayerComponent[entity].layer.weights.GetLength(0);
        Array.Resize(ref outputComponent[entity].output, neuronCount);
        Parallel.For(0, neuronCount, parallelOptions,
            neuron => { outputComponent[entity].output[neuron] = LastNeuronSynapsis(entity, neuron, inputs); });
        return outputComponent[entity].output;
    }

    private float FirstNeuronSynapsis(uint entity, int neuron, float[] inputs)
    {
        float a = 0;
        var weights = inputLayerComponent[entity].layer.weights;
        int cols = weights.GetLength(1);

        // treat last column as bias: available input columns = cols - 1
        int inputCols = Math.Max(0, cols - 1);
        int loopCols = Math.Min(inputCols, inputs?.Length ?? 0);

        for (int i = 0; i < loopCols; i++)
        {
            a += weights[neuron, i] * inputs[i];
        }

        // add bias if present (use last column)
        if (cols >= 1)
        {
            a += biasComponent[entity].X * weights[neuron, cols - 1];
        }

        return (float)Math.Tanh(a / sigmoidComponent[entity].X);
    }

    private float NeuronSynapsis(uint entity, int neuron, float[] inputs, int layer)
    {
        float a = 0;
        var weights = hiddenLayerComponent[entity].hiddenLayers[layer].weights;
        int cols = weights.GetLength(1);

        // last column is bias, so iterate only up to cols - 1
        int inputCols = Math.Max(0, cols - 1);
        int loopCols = Math.Min(inputCols, inputs?.Length ?? 0);

        for (int i = 0; i < loopCols; i++)
        {
            a += weights[neuron, i] * inputs[i];
        }

        if (cols >= 1)
        {
            a += biasComponent[entity].X * weights[neuron, cols - 1];
        }

        return (float)Math.Tanh(a / sigmoidComponent[entity].X);
    }

    private float LastNeuronSynapsis(uint entity, int neuron, float[] inputs)
    {
        float a = 0;
        var weights = outputLayerComponent[entity].layer.weights;
        int cols = weights.GetLength(1);

        int inputCols = Math.Max(0, cols - 1);
        int loopCols = Math.Min(inputCols, inputs?.Length ?? 0);

        for (int i = 0; i < loopCols; i++)
        {
            a += weights[neuron, i] * inputs[i];
        }

        if (cols >= 1)
        {
            a += biasComponent[entity].X * weights[neuron, cols - 1];
        }

        return (float)Math.Tanh(a / sigmoidComponent[entity].X);
    }

}

public class ActiveBrainComponent : ECSComponent
{
    public bool Active;

    public ActiveBrainComponent(bool active = true)
    {
        Active = active;
    }
}
