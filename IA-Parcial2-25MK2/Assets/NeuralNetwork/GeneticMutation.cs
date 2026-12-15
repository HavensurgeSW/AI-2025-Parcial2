using System;
using IA_Library_MK2.NN;

namespace MKFinal.NN
{
    public static class GeneticMutation
    {

        public static bool TryAddNeuronToHiddenLayer(NeuralNetwork brain, int hiddenLayerIndex)
        {
            if (brain == null ||
                brain.layers == null ||
                hiddenLayerIndex < 0 ||
                hiddenLayerIndex >= brain.layers.Count - 2)
            {
                return false;
            }

            int targetLayerIndex = hiddenLayerIndex + 1;
            int nextLayerIndex = targetLayerIndex + 1;

            NeuronLayer targetLayer = brain.layers[targetLayerIndex];
            NeuronLayer nextLayer = brain.layers[nextLayerIndex];

            if (targetLayer == null || nextLayer == null)
                return false;

            NeuronLayer expandedTargetLayer = new NeuronLayer(
                targetLayer.InputsCount,
                targetLayer.NeuronsCount + 1,
                brain.bias,
                brain.p);

            for (int neuronIndex = 0;
                neuronIndex < targetLayer.NeuronsCount;
                neuronIndex++)
            {
                Array.Copy(
                    targetLayer.neurons[neuronIndex].weights,
                    expandedTargetLayer.neurons[neuronIndex].weights,
                    targetLayer.InputsCount);
            }

            NeuronLayer expandedNextLayer = new NeuronLayer(
                nextLayer.InputsCount + 1,
                nextLayer.NeuronsCount,
                brain.bias,
                brain.p);

            for (int neuronIndex = 0;
                neuronIndex < nextLayer.NeuronsCount;
                neuronIndex++)
            {
                Array.Copy(
                    nextLayer.neurons[neuronIndex].weights,
                    expandedNextLayer.neurons[neuronIndex].weights,
                    nextLayer.InputsCount);

                expandedNextLayer.neurons[neuronIndex].weights[nextLayer.InputsCount] = 0.0f;
            }

            brain.layers[targetLayerIndex] = expandedTargetLayer;
            brain.layers[nextLayerIndex] = expandedNextLayer;

            int totalWeightsCount = 0;
            foreach (NeuronLayer layer in brain.layers)
                totalWeightsCount += layer.totalWeights;

            brain.totalWeightsCount = totalWeightsCount;
            return true;
        }
    }
}