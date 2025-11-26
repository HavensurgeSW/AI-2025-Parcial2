using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using IA_Library_MK2.NN;

namespace IA_Library_MK2.ECS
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

            // Simulation configuration fields
            public int EliteCount;
            public float MutationChance;
            public float MutationRate;
            public int Generation;

            // Optional metadata / global params (kept for convenience)
            // If you need per-neuron parameters other than biases/p, add them to LayerWeights.
            public Dictionary<string, string> Meta;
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

        public static void SaveBrain(string filePath, BrainSaveData data, bool prettyPrint = true)
        {
            if (string.IsNullOrEmpty(filePath))
                throw new ArgumentException(nameof(filePath));
            if (data == null)
                throw new ArgumentNullException(nameof(data));

            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(filePath)) ?? string.Empty);

            string json = JsonUtility.ToJson(data, prettyPrint);
            File.WriteAllText(filePath, json);
        }

        /// <summary>
        /// Load BrainSaveData from disk. Returns null if file not found or deserialization fails.
        /// </summary>
        public static BrainSaveData LoadBrain(string filePath)
        {
            if (string.IsNullOrEmpty(filePath))
                throw new ArgumentException(nameof(filePath));
            if (!File.Exists(filePath))
                return null;

            try
            {
                string json = File.ReadAllText(filePath);
                return JsonUtility.FromJson<BrainSaveData>(json);
            }
            catch
            {
                return null;
            }
        }

        // -----------------------
        // Conversion helpers
        // -----------------------

        public static BrainSaveData FromNeuralNetwork(NeuralNetwork brain)
        {
            if (brain == null) return null;

            var data = new BrainSaveData();
            data.InputCount = brain.inputsCount;
            data.OutputCount = brain.outputs != null ? brain.outputs.Length : 0;

            // Hidden layers
            var hiddenLayers = brain.GetHiddenLayers();
            data.HiddenLayerCount = hiddenLayers != null ? hiddenLayers.Length : 0;
            data.NeuronsPerHiddenLayer = data.HiddenLayerCount > 0
                ? hiddenLayers.Select(l => l.neuronCount).ToArray()
                : Array.Empty<int>();

            data.Inputs = brain.inputs != null ? (float[])brain.inputs.Clone() : null;
            data.Outputs = brain.outputs != null ? (float[])brain.outputs.Clone() : null;

            data.LayerWeights = new List<LayerWeights>();

            // Use the runtime layers list to pull per-layer weights and sizes
            foreach (var layer in brain.layers)
            {
                var lw = new LayerWeights();
                lw.FromCount = layer.InputsCount;
                lw.ToCount = layer.NeuronsCount;
                lw.Weights = layer.GetWeights() ?? Array.Empty<float>();

                // NeuronLayer stores bias/p privately; fall back to network-wide bias/p
                lw.Biases = Enumerable.Repeat(brain.bias, lw.ToCount).ToArray();
                lw.P = Enumerable.Repeat(brain.p, lw.ToCount).ToArray();

                data.LayerWeights.Add(lw);
            }

            return data;
        }

        public static NeuralNetwork ToNeuralNetwork(BrainSaveData data)
        {
            if (data == null) return null;

            int[] hidden = data.NeuronsPerHiddenLayer ?? Array.Empty<int>();

            // Determine bias/p from first layer's Biases/P if present, otherwise use defaults
            float bias = 1f;
            float p = 0.5f;
            if (data.LayerWeights != null && data.LayerWeights.Count > 0)
            {
                var first = data.LayerWeights[0];
                if (first.Biases != null && first.Biases.Length > 0) bias = first.Biases[0];
                if (first.P != null && first.P.Length > 0) p = first.P[0];
            }

            var brain = new NeuralNetwork(data.InputCount, hidden, data.OutputCount, bias, p);

            // Concatenate per-layer flattened weights into the single array expected by SetWeights
            if (data.LayerWeights != null && data.LayerWeights.Count > 0)
            {
                int total = data.LayerWeights.Sum(l => (l.Weights?.Length) ?? 0);
                var all = new float[total];
                int offset = 0;
                foreach (var l in data.LayerWeights)
                {
                    if (l.Weights == null) continue;
                    Array.Copy(l.Weights, 0, all, offset, l.Weights.Length);
                    offset += l.Weights.Length;
                }

                // Only set weights if sizes match - SetWeights will apply them appropriately in the runtime class
                if (all.Length > 0)
                {
                    try
                    {
                        brain.SetWeights(all);
                    }
                    catch
                    {
                        // If SetWeights fails due to mismatch, leave default weights: caller can handle/log
                    }
                }
            }

            // Restore inputs/outputs if present
            if (data.Inputs != null) brain.inputs = (float[])data.Inputs.Clone();
            if (data.Outputs != null) brain.outputs = (float[])data.Outputs.Clone();

            return brain;
        }

        // -----------------------
        // NeuralData conversion
        // -----------------------

        public static BrainSaveData FromNeuralData(NeuralData nd)
        {
            if (nd == null) return null;

            var data = FromNeuralNetwork(nd.brainStructure) ?? new BrainSaveData();

            data.EliteCount = nd.eliteCount;
            data.MutationChance = nd.mutationChance;
            data.MutationRate = nd.mutationRate;
            data.Generation = nd.generationCount;

            return data;
        }

        public static NeuralData ToNeuralData(BrainSaveData data)
        {
            if (data == null) return null;

            var nd = new NeuralData();

            nd.eliteCount = data.EliteCount;
            nd.mutationChance = data.MutationChance;
            nd.mutationRate = data.MutationRate;
            nd.generationCount = data.Generation;

            nd.brainStructure = ToNeuralNetwork(data);

            return nd;
        }
    }
}