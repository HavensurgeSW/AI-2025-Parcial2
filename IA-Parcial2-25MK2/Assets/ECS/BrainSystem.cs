using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace IA_Library_MK2.ECS
{
    public class BrainSystem : ECSSystem
    {
        private ParallelOptions parallelOptions;

        private IDictionary<uint, InputLayerComponent> inputLayerComponent;
        private IDictionary<uint, HiddenLayerComponent> hiddenLayerComponent;
        private IDictionary<uint, OutputLayerComponent> outputLayerComponent;
        private IDictionary<uint, OutputComponent> outputComponent;
        private IDictionary<uint, InputComponent> inputComponent;
        private IDictionary<uint, BiasComponent> biasComponent;
        private IDictionary<uint, SigmoidComponent> sigmoidComponent;
        private IDictionary<uint, ActiveComponent> activeComponent;

        private IEnumerable<uint> queriedEntities;

        public override void Initialize()
        {
            parallelOptions = new ParallelOptions { MaxDegreeOfParallelism = 64 };
        }

        protected override void PreExecute(float deltaTime)
        {
            inputLayerComponent = ECSManager.GetComponents<InputLayerComponent>();
            hiddenLayerComponent = ECSManager.GetComponents<HiddenLayerComponent>();
            outputLayerComponent = ECSManager.GetComponents<OutputLayerComponent>();
            outputComponent = ECSManager.GetComponents<OutputComponent>();
            inputComponent = ECSManager.GetComponents<InputComponent>();
            biasComponent = ECSManager.GetComponents<BiasComponent>();
            sigmoidComponent = ECSManager.GetComponents<SigmoidComponent>();
            activeComponent = ECSManager.GetComponents<ActiveComponent>();

            queriedEntities = ECSManager.GetEntitiesWithComponentTypes(
                typeof(InputLayerComponent),
                typeof(HiddenLayerComponent),
                typeof(OutputLayerComponent),
                typeof(OutputComponent),
                typeof(InputComponent),
                typeof(BiasComponent),
                typeof(SigmoidComponent),
                typeof(ActiveComponent)
            );

        }

        protected override void Execute(float deltaTime)
        {
            Parallel.ForEach(queriedEntities, parallelOptions, entity =>
            {
                try
                {
                    // Defensive checks with explicit messages to locate missing/malformed components
                    if (activeComponent == null || !activeComponent.ContainsKey(entity) || activeComponent[entity] == null)
                    {
                        Debug.LogError($"BrainSystem: missing ActiveComponent for entity {entity}, skipping.");
                        return;
                    }

                    if (!activeComponent[entity].active) return;

                    if (inputComponent == null || !inputComponent.ContainsKey(entity) || inputComponent[entity] == null)
                    {
                        Debug.LogError($"BrainSystem: missing InputComponent for entity {entity}, skipping.");
                        return;
                    }

                    if (inputComponent[entity].inputs == null)
                    {
                        Debug.LogError($"BrainSystem: InputComponent.inputs null for entity {entity}, skipping.");
                        return;
                    }

                    if (inputLayerComponent == null || !inputLayerComponent.ContainsKey(entity) || inputLayerComponent[entity] == null)
                    {
                        Debug.LogError($"BrainSystem: missing InputLayerComponent for entity {entity}, skipping.");
                        return;
                    }

                    if (outputComponent == null || !outputComponent.ContainsKey(entity) || outputComponent[entity] == null)
                    {
                        Debug.LogError($"BrainSystem: missing OutputComponent for entity {entity}, skipping.");
                        return;
                    }

                    if (hiddenLayerComponent == null || !hiddenLayerComponent.ContainsKey(entity) || hiddenLayerComponent[entity] == null)
                    {
                        Debug.LogError($"BrainSystem: missing HiddenLayerComponent for entity {entity}, skipping.");
                        return;
                    }

                    if (outputLayerComponent == null || !outputLayerComponent.ContainsKey(entity) || outputLayerComponent[entity] == null)
                    {
                        Debug.LogError($"BrainSystem: missing OutputLayerComponent for entity {entity}, skipping.");
                        return;
                    }

                    if (biasComponent == null || !biasComponent.ContainsKey(entity) || biasComponent[entity] == null)
                    {
                        Debug.LogError($"BrainSystem: missing BiasComponent for entity {entity}, skipping.");
                        return;
                    }

                    if (sigmoidComponent == null || !sigmoidComponent.ContainsKey(entity) || sigmoidComponent[entity] == null)
                    {
                        Debug.LogError($"BrainSystem: missing SigmoidComponent for entity {entity}, skipping.");
                        return;
                    }

                    // Now run synapsis stages (these methods will validate layer internals)
                    var firstLayerOutput = FirstLayerSynapsis(entity, inputComponent[entity].inputs);
                    inputComponent[entity].size = firstLayerOutput.Length;
                    inputComponent[entity].inputs = firstLayerOutput;

                    var hiddenLayers = hiddenLayerComponent[entity].hiddenLayers;
                    if (hiddenLayers != null && hiddenLayers.Length > 0)
                    {
                        for (int layerIndex = 0; layerIndex < hiddenLayers.Length; layerIndex++)
                        {
                            outputComponent[entity].output = new float[hiddenLayers[layerIndex].neuronCount];
                            LayerSynapsis(entity, inputComponent[entity].inputs, layerIndex, ref inputComponent[entity].size);
                            inputComponent[entity].inputs = outputComponent[entity].output;
                        }
                    }

                    outputComponent[entity].output = OutputLayerSynapsis(entity, inputComponent[entity].inputs, ref inputComponent[entity].size);
                }
                catch (Exception ex)
                {
                    // Clear, specific log that includes entity id and exception (helps find root cause)
                    Debug.LogError($"BrainSystem.Execute: exception for entity {entity}: {ex.GetType().Name} - {ex.Message}\n{ex.StackTrace}");
                    // Re-throw so Parallel.For can aggregate and show stack trace if needed
                    throw;
                }
            });
        }

        protected override void PostExecute(float deltaTime)
        {
        }

        // Weighted sum using stored weights (neurons x inputs)
        private float[] FirstLayerSynapsis(uint entity, float[] inputs)
        {
            if (inputLayerComponent == null || !inputLayerComponent.ContainsKey(entity) || inputLayerComponent[entity] == null)
                throw new NullReferenceException($"FirstLayerSynapsis: InputLayerComponent missing for entity {entity}.");

            var layer = inputLayerComponent[entity].layer;
            if (layer == null) throw new NullReferenceException($"FirstLayerSynapsis: layer is null for entity {entity}.");
            if (layer.weights == null) throw new NullReferenceException($"FirstLayerSynapsis: layer.weights is null for entity {entity}.");

            int neurons = layer.neuronCount;
            float[,] weights = layer.weights;

            if (inputs == null) throw new NullReferenceException($"FirstLayerSynapsis: inputs is null for entity {entity}.");

            float bias = biasComponent[entity].bias;
            float sigmoid = sigmoidComponent[entity].sigmoid;

            float[] output = new float[neurons];

            Parallel.For(0, neurons, parallelOptions, n =>
            {
                float sum = 0f;
                for (int i = 0; i < inputs.Length; i++)
                {
                    sum += inputs[i] * weights[n, i];
                }
                // Activation
                output[n] = (float)Math.Tanh((sum + bias) / sigmoid);
            });

            return output;
        }

        private void LayerSynapsis(uint entity, float[] inputs, int hiddenLayerIndex, ref int size)
        {
            if (hiddenLayerComponent == null || !hiddenLayerComponent.ContainsKey(entity) || hiddenLayerComponent[entity] == null)
                throw new NullReferenceException($"LayerSynapsis: HiddenLayerComponent missing for entity {entity}.");

            var layer = hiddenLayerComponent[entity].hiddenLayers[hiddenLayerIndex];
            if (layer == null) throw new NullReferenceException($"LayerSynapsis: hidden layer {hiddenLayerIndex} is null for entity {entity}.");
            if (layer.weights == null) throw new NullReferenceException($"LayerSynapsis: hidden layer.weights is null for entity {entity}.");

            int neurons = layer.neuronCount;
            float[,] weights = layer.weights;
            float bias = biasComponent[entity].bias;
            float sigmoid = sigmoidComponent[entity].sigmoid;

            size = neurons;

            Parallel.For(0, neurons, parallelOptions, n =>
            {
                float sum = 0f;
                for (int i = 0; i < inputs.Length; i++)
                {
                    sum += inputs[i] * weights[n, i];
                }
                outputComponent[entity].output[n] = (float)Math.Tanh((sum + bias) / sigmoid);
            });
        }

        private float[] OutputLayerSynapsis(uint entity, float[] inputs, ref int size)
        {
            if (outputLayerComponent == null || !outputLayerComponent.ContainsKey(entity) || outputLayerComponent[entity] == null)
                throw new NullReferenceException($"OutputLayerSynapsis: OutputLayerComponent missing for entity {entity}.");

            var layer = outputLayerComponent[entity].layer;
            if (layer == null) throw new NullReferenceException($"OutputLayerSynapsis: layer is null for entity {entity}.");
            if (layer.weights == null) throw new NullReferenceException($"OutputLayerSynapsis: layer.weights is null for entity {entity}.");

            int neurons = layer.neuronCount;
            float[,] weights = layer.weights;
            float bias = biasComponent[entity].bias;
            float sigmoid = sigmoidComponent[entity].sigmoid;

            size = neurons;
            float[] output = new float[neurons];

            Parallel.For(0, neurons, parallelOptions, n =>
            {
                float sum = 0f;
                for (int i = 0; i < inputs.Length; i++)
                {
                    sum += inputs[i] * weights[n, i];
                }
                output[n] = (float)Math.Tanh((sum + bias) / sigmoid);
            });

            return output;
        }
    }
}

