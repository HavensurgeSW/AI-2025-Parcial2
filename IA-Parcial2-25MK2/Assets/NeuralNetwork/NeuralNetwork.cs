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
        public float[] inputs;
        public float[] outputs;
        public float bias = 1;
        public float p = 0.5f;
    

        public NeuralNetwork()
        {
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
            fitness = 1;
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
    }
}
