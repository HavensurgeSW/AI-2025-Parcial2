using System;
using System.Collections.Generic;
using System.IO;
using IA_Library_MK2.NN;
using Newtonsoft.Json;

namespace MKFinal.Utils
{
    public static class SaveSystem
    {
        [Serializable]
        public class BrainSaveData
        {
            public int InputCount;
            public int OutputCount;
            public int HiddenLayerCount;
            public int[] NeuronsPerHiddenLayer;

            public float[] Inputs;
            public float[] Outputs;

            public List<LayerWeights> LayerWeights;

            public int EliteCount;
            public float MutationChance;
            public float MutationRate;
            public int Generation;

            public Dictionary<string, string> Meta;
        }

        [Serializable]
        public class BrainListSaveData
        {
            public int Generation;
            public List<BrainSaveData> Brains;
        }

        [Serializable]
        public class LayerWeights
        {
            public int FromCount;
            public int ToCount;
            public float[] Weights;
            public float[] Biases;
            public float[] P;
        }

        public static void SaveToJson(string path, NeuralNetwork brain)
        {
            if (brain == null)
                throw new ArgumentNullException(nameof(brain));

            WriteJson(path, ToBrainSaveData(brain));
        }

        public static void SaveToJson(string path, List<NeuralNetwork> brains)
        {
            SaveToJson(path, brains, 0);
        }

        public static void SaveToJson(string path, List<NeuralNetwork> brains, int generation)
        {
            if (brains == null)
                throw new ArgumentNullException(nameof(brains));

            BrainListSaveData data = new BrainListSaveData
            {
                Generation = generation,
                Brains = new List<BrainSaveData>()
            };

            for (int i = 0; i < brains.Count; i++)
            {
                if (brains[i] == null)
                    throw new ArgumentException($"Brain at index {i} is null.", nameof(brains));

                data.Brains.Add(ToBrainSaveData(brains[i]));
            }

            WriteJson(path, data);
        }

        public static NeuralNetwork LoadFromJson(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("A file path is required.", nameof(path));

            string json = File.ReadAllText(path);
            BrainSaveData data = JsonConvert.DeserializeObject<BrainSaveData>(json);

            if (data == null)
                throw new InvalidDataException("The JSON file did not contain brain data.");

            return ToNeuralNetwork(data);
        }

        public static List<NeuralNetwork> LoadNetworksFromJson(string path)
        {
            int ignoredGeneration;
            return LoadNetworksFromJson(path, out ignoredGeneration);
        }

        public static List<NeuralNetwork> LoadNetworksFromJson(string path, out int generation)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("A file path is required.", nameof(path));

            string json = File.ReadAllText(path);
            BrainListSaveData data = JsonConvert.DeserializeObject<BrainListSaveData>(json);

            if (data == null || data.Brains == null)
                throw new InvalidDataException("The JSON file did not contain a brain list.");

            generation = data.Generation;

            List<NeuralNetwork> brains = new List<NeuralNetwork>();

            foreach (BrainSaveData brainData in data.Brains)
            {
                if (brainData == null)
                    throw new InvalidDataException("The brain list contains an empty entry.");

                brains.Add(ToNeuralNetwork(brainData));
            }

            return brains;
        }

        public static BrainSaveData ToBrainSaveData(NeuralNetwork brain)
        {
            if (brain == null)
                throw new ArgumentNullException(nameof(brain));

            if (brain.layers == null || brain.layers.Count < 2)
                throw new InvalidDataException("The neural network must have an input layer and an output layer.");

            List<int> hiddenLayers = new List<int>();

            for (int i = 1; i < brain.layers.Count - 1; i++)
                hiddenLayers.Add(brain.layers[i].NeuronsCount);

            BrainSaveData data = new BrainSaveData
            {
                InputCount = brain.inputsCount,
                OutputCount = brain.layers[brain.layers.Count - 1].NeuronsCount,
                HiddenLayerCount = hiddenLayers.Count,
                NeuronsPerHiddenLayer = hiddenLayers.ToArray(),
                Inputs = brain.inputs == null ? null : (float[])brain.inputs.Clone(),
                Outputs = brain.outputs == null ? null : (float[])brain.outputs.Clone(),
                LayerWeights = new List<LayerWeights>()
            };

            foreach (IA_Library_MK2.NN.NeuronLayer layer in brain.layers)
            {
                float[] biases = new float[layer.NeuronsCount];
                float[] ps = new float[layer.NeuronsCount];

                for (int i = 0; i < layer.NeuronsCount; i++)
                {
                    biases[i] = brain.bias;
                    ps[i] = brain.p;
                }

                data.LayerWeights.Add(new LayerWeights
                {
                    FromCount = layer.InputsCount,
                    ToCount = layer.NeuronsCount,
                    Weights = (float[])layer.GetWeights().Clone(),
                    Biases = biases,
                    P = ps
                });
            }

            return data;
        }

        public static NeuralNetwork ToNeuralNetwork(BrainSaveData data)
        {
            if (data == null)
                throw new ArgumentNullException(nameof(data));

            if (data.InputCount <= 0 || data.OutputCount <= 0)
                throw new InvalidDataException("InputCount and OutputCount must be greater than zero.");

            int[] hidden = data.NeuronsPerHiddenLayer ?? new int[0];
            float bias = 1f;
            float p = 0.5f;

            if (data.LayerWeights == null || data.LayerWeights.Count == 0)
                throw new InvalidDataException("The save data does not contain layer weights.");

            LayerWeights firstLayer = data.LayerWeights[0];

            if (firstLayer == null)
                throw new InvalidDataException("The first layer entry is missing.");

            if (firstLayer.Biases != null && firstLayer.Biases.Length > 0)
                bias = firstLayer.Biases[0];

            if (firstLayer.P != null && firstLayer.P.Length > 0)
                p = firstLayer.P[0];

            NeuralNetwork brain = NeuralNetwork.CreateBrain(
                data.InputCount,
                hidden,
                data.OutputCount,
                bias,
                p);

            if (data.LayerWeights.Count != brain.layers.Count)
                throw new InvalidDataException("The saved layer count does not match the saved network topology.");

            List<float> allWeights = new List<float>();

            for (int i = 0; i < brain.layers.Count; i++)
            {
                IA_Library_MK2.NN.NeuronLayer networkLayer = brain.layers[i];
                LayerWeights savedLayer = data.LayerWeights[i];

                if (savedLayer == null ||
                    savedLayer.FromCount != networkLayer.InputsCount ||
                    savedLayer.ToCount != networkLayer.NeuronsCount)
                {
                    throw new InvalidDataException("A saved layer does not match the network topology.");
                }

                if (savedLayer.Weights == null ||
                    savedLayer.Weights.Length != networkLayer.totalWeights)
                {
                    throw new InvalidDataException("A saved layer has an invalid number of weights.");
                }

                allWeights.AddRange(savedLayer.Weights);
            }

            brain.SetWeights(allWeights.ToArray());

            if (data.Inputs != null)
            {
                if (data.Inputs.Length != data.InputCount)
                    throw new InvalidDataException("The saved inputs do not match InputCount.");

                brain.inputs = (float[])data.Inputs.Clone();
            }

            if (data.Outputs != null)
            {
                if (data.Outputs.Length != data.OutputCount)
                    throw new InvalidDataException("The saved outputs do not match OutputCount.");

                brain.outputs = (float[])data.Outputs.Clone();
            }

            return brain;
        }

        private static void WriteJson(string path, object data)
        {
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("A file path is required.", nameof(path));

            string fullPath = Path.GetFullPath(path);
            string directory = Path.GetDirectoryName(fullPath);

            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            string json = JsonConvert.SerializeObject(data, Formatting.Indented);
            File.WriteAllText(fullPath, json);
        }
    }
}