using System;
using System.Collections.Generic;
using System.Threading.Tasks;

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
            parallelOptions = new ParallelOptions { MaxDegreeOfParallelism = 32 };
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
                if (!activeComponent[entity].active) return;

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
            });
        }

        protected override void PostExecute(float deltaTime)
        {
        }

        // Weighted sum using stored weights (neurons x inputs)
        private float[] FirstLayerSynapsis(uint entity, float[] inputs)
        {
            var layer = inputLayerComponent[entity].layer;
            int neurons = layer.neuronCount;
            float[,] weights = layer.weights;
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
            var layer = hiddenLayerComponent[entity].hiddenLayers[hiddenLayerIndex];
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
            var layer = outputLayerComponent[entity].layer;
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

