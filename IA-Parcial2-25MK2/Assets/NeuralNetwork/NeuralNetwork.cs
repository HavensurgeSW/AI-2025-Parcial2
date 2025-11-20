using IA_Library_MK2.ECS;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace IA_Library_MK2.NN
{
    public class NeuralNetwork
    {
        public List<NeuronLayer> layers = new List<NeuronLayer>();
        public int totalWeightsCount = 0;
        public int inputsCount = 0;
        public float fitness = 1;
        public float fitnessReward = 0f;
        public float fitnessMultiplier = 1f;
        public float[] inputs;
        public float[] outputs;
        public float bias = 1;
        public float p = 0.5f;
    

        public NeuralNetwork()
        {

        }   
        public NeuralNetwork(NeuralNetwork brain)
        {
            bias = brain.bias;
            p = brain.p;
            inputsCount = brain.inputsCount;
            totalWeightsCount = brain.totalWeightsCount;

            layers = new List<NeuronLayer>(brain.layers.Count);
            foreach (var layer in brain.layers)
            {
                NeuronLayer newLayer = new NeuronLayer(layer.InputsCount, layer.NeuronsCount, bias, p);
                float[] weights = layer.GetWeights();
                newLayer.SetWeights(weights, 0);
                layers.Add(newLayer);
            }

            // Clone inputs/outputs arrays if present so instances don't share arrays
            inputs = brain.inputs != null ? (float[])brain.inputs.Clone() : null;
            outputs = brain.outputs != null ? (float[])brain.outputs.Clone() : null;

            // copy fitness-related values as a snapshot (they will be managed per-episode)
            fitness = brain.fitness;
            fitnessReward = brain.fitnessReward;
            fitnessMultiplier = brain.fitnessMultiplier;
        }   
        public NeuralNetwork(int inputsCount, int[] hiddenLayer, int outputsCount, float bias, float p)
        {
            this.inputsCount = inputsCount;
            this.bias = bias;
            this.p = p;
        }

        public static NeuralNetwork CreateBrain(int inputsCount, int[] HiddenLayers, int outputsCount, float bias, float sigmoid)
        {
            NeuralNetwork newbrain = new NeuralNetwork();

            newbrain.AddFirstNeuronLayer(inputsCount, bias, sigmoid);

            for (int i = 0; i < HiddenLayers.Length; i++)
            {
                newbrain.AddNeuronLayer(HiddenLayers[i], bias, sigmoid);
            }

            newbrain.AddNeuronLayer(outputsCount, bias, sigmoid);

            return newbrain;
        }
        public bool AddFirstNeuronLayer(int inputsCount, float bias, float p)
        {
            if (layers.Count != 0)
            {
                return false;
            }

            this.inputsCount = inputsCount;

            return AddNeuronLayer(inputsCount, inputsCount, bias, p);
        }
        public bool AddNeuronLayer(int neuronsCount, float bias, float p)
        {
            if (layers.Count == 0)
            {
                return false;
            }

            return AddNeuronLayer(layers[layers.Count - 1].OutputsCount, neuronsCount, bias, p);
        }

        public void ResetFitness()
        {
            // Reset the fitness state for a new episode/generation:
            // - baseline fitness remains (1) to avoid zero-probability
            // - per-episode accumulated reward and multiplier must be reset
            fitness = 1f;
            fitnessReward = 0f;
            fitnessMultiplier = 1f;
        }
        public void ApplyFitness()
        {
            // Defensive guards: ensure multiplier/reward are sane
            if (float.IsNaN(fitnessMultiplier) || float.IsInfinity(fitnessMultiplier))
                fitnessMultiplier = 1f;
            if (float.IsNaN(fitnessReward) || float.IsInfinity(fitnessReward))
                fitnessReward = 0f;

            // Prevent negative multiplier from flipping selection in unexpected ways
            fitnessMultiplier = Math.Max(0f, fitnessMultiplier);

            fitness = fitness * fitnessMultiplier + fitnessReward;

            // Keep fitness non-negative
            fitness = Math.Max(0f, fitness);
        }

        private bool AddNeuronLayer(int inputsCount, int neuronsCount, float bias, float p)
        {
            if (layers.Count > 0 && layers[layers.Count - 1].OutputsCount != inputsCount)
            {
                return false;
            }

            NeuronLayer layer = new NeuronLayer(inputsCount, neuronsCount, bias, p);

            totalWeightsCount += inputsCount * neuronsCount;

            layers.Add(layer);

            return true;
        }

        public Layer GetInputLayer()
        {
            int id = layers[0].neurons.Length;
            float[,] weights = new float[layers[0].neurons.Length, layers[0].neurons[0].weights.Length];
            for (int i = 0; i < layers[0].neurons.Length; i++)
            {
                for (var j = 0; j < layers[0].neurons[i].weights.Length; j++)
                {
                    weights[i, j] = layers[0].neurons[i].GetWeights()[j];
                }
            }

            Layer layer = new Layer(id, weights);
            return layer;
        }

        public Layer GetOutputLayer()
        {
            int lastIndex = layers.Count - 1;
            int id = layers[lastIndex].neurons.Length;
            float[,] weights = new float[layers[lastIndex].neurons.Length, layers[lastIndex].neurons[0].weights.Length];
            for (var index = 0; index < layers[lastIndex].neurons.Length; index++)
            {
                for (var j = 0; j < layers[lastIndex].neurons[index].weights.Length; j++)
                {
                    weights[index, j] = layers[lastIndex].neurons[index].GetWeights()[j];
                }
            }

            Layer layer = new Layer(id, weights);
            return layer;
        }

        public Layer[] GetHiddenLayers()
        {
            Layer[] layersToReturn = new Layer[layers.Count - 2 > 0 ? layers.Count - 2 : 0];
            var count = 0;
            for (var k = 0; k < this.layers.Count; k++)
            {
                if (k == 0 || k == this.layers.Count - 1)
                {
                    continue;
                }

                int id = layers[k].neurons.Length;
                float[,] weights = new float[layers[k].neurons.Length, layers[k].neurons[0].weights.Length];
                for (var index = 0; index < layers[k].neurons.Length; index++)
                {
                    for (var j = 0; j < layers[k].neurons[index].weights.Length; j++)
                    {
                        weights[index, j] = layers[k].neurons[index].GetWeights()[j];
                    }
                }

                layersToReturn[count] = new Layer(id, weights);
                count++;
            }

            return layersToReturn;
        }

        public float[] GetWeights()
        {
            float[] weights = new float[totalWeightsCount];
            int id = 0;

            for (int i = 0; i < layers.Count; i++)
            {
                float[] ws = layers[i].GetWeights();

                for (int j = 0; j < ws.Length; j++)
                {
                    weights[id] = ws[j];
                    id++;
                }
            }

            return weights;
        }

        public void SetWeights(float[] newWeights)
        {
            int fromId = 0;

            for (int i = 0; i < layers.Count; i++)
            {
                fromId = layers[i].SetWeights(newWeights, fromId);
            }
        }
    }
}
