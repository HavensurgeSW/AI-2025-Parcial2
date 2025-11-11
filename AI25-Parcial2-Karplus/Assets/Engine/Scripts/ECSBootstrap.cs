using System;
using UnityEngine;

// Attach this to an empty GameObject in your scene.
public class ECSBootstrap : MonoBehaviour
{
    [Header("Network shape")]
    public int inputCount = 3;
    public int[] hiddenLayerSizes = new int[] { 3 }; // keep equal-or-compatible sizes to avoid index errors
    public int outputCount = 2;

    [Header("Modifiers")]
    public float biasValue = 1f;
    public float sigmoidValue = 1f;

    [Header("Debug")]
    public bool logEachFrame = true;

    private uint entityId;

    void Start()
    {
        // Initialize ECS and systems
        ECSManager.Init();

        // Create a single test entity with all required components
        entityId = ECSManager.CreateEntity();

        // Build layers sized to avoid index errors in Brain_System:
        // Brain_System expects inputLayer.layer.weights[neuron, i] with neuron up to inputs.Length,
        // and it iterates neurons up to inputs.Length in FirstLayerSynapsis.
        // For safety we use neuronCount == inputCount and columns == inputCount.
        var inputLayer = new LayerBS(inputCount, inputCount);
        inputLayer.FillRandom();

        // Hidden layers: set each hidden layer weights to [neurons, prevOutputs]
        LayerBS[] hiddenLayers = new LayerBS[hiddenLayerSizes.Length];
        int prevSize = inputCount;
        for (int h = 0; h < hiddenLayerSizes.Length; h++)
        {
            int neurons = hiddenLayerSizes[h];
            hiddenLayers[h] = new LayerBS(neurons, prevSize);
            hiddenLayers[h].FillRandom();
            prevSize = neurons;
        }

        // Output layer weights: [outputCount, prevHiddenSize]
        var outputLayer = new LayerBS(outputCount, prevSize);
        outputLayer.FillRandom();

        // Create and add components (constructors exist in your codebase)
        try
        {
            ECSManager.AddComponent<InputLayerComponent>(entityId, new InputLayerComponent(inputLayer));
            ECSManager.AddComponent<HiddenLayerComponent>(entityId, new HiddenLayerComponent(hiddenLayers));
            ECSManager.AddComponent<OutputLayerComponent>(entityId, new OutputLayerComponent(outputLayer));

            ECSManager.AddComponent<BiasComponent>(entityId, new BiasComponent(biasValue));
            ECSManager.AddComponent<SigmoidComponent>(entityId, new SigmoidComponent(sigmoidValue));

            // InputComponent: provide initial inputs (length == inputCount)
            float[] initialInputs = new float[inputCount];
            for (int i = 0; i < inputCount; i++) initialInputs[i] = (i == 0) ? 1f : 0f; // simple test vector
            ECSManager.AddComponent<InputComponent>(entityId, new InputComponent(initialInputs, initialInputs.Length));

            // OutputComponent: initial output array sized to largest layer (HiddenLayerComponent.SetHighestLayerSize will be called below)
            // Use a slack size; Brain_System will resize as needed.
            ECSManager.AddComponent<OutputComponent>(entityId, new OutputComponent(new float[Math.Max(prevSize, inputCount)]));

            // If HiddenLayerComponent has SetHighestLayerSize() call it to ensure HiggestLayerSize is set.
            var hiddenComp = ECSManager.GetComponent<HiddenLayerComponent>(entityId);
            try
            {
                hiddenComp.SetHighestLayerSize();
            }
            catch (Exception)
            {
                // ignore if not necessary or implemented differently
            }

            Debug.Log($"[ECSBootstrap] Entity {entityId} created with input={inputCount}, hidden=[{string.Join(",", hiddenLayerSizes)}], output={outputCount}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"[ECSBootstrap] Failed to add components: {ex}");
        }
    }

    void Update()
    {
        // Run all systems (this will execute Brain_System)
        ECSManager.Tick(Time.deltaTime);

        if (!logEachFrame) return;

        // Read the output component and print for quick verification
        try
        {
            var outComp = ECSManager.GetComponent<OutputComponent>(entityId);
            var inComp = ECSManager.GetComponent<InputComponent>(entityId);
            if (outComp != null && inComp != null)
            {
                string outStr = outComp.output != null ? string.Join(", ", outComp.output) : "null";
                string inStr = inComp.inputs != null ? string.Join(", ", inComp.inputs) : "null";
                Debug.Log($"[ECSBootstrap] Entity {entityId} inputs=[{inStr}] outputs=[{outStr}]");
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[ECSBootstrap] Read error: {ex.Message}");
        }
    }
}