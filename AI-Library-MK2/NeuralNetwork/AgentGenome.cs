using IA_Library_MK2.NN;
using System;
using System.Collections.Generic;

namespace IA_Library_MK2.NN
{
    public sealed class AgentGenome
    {
        public enum Species
        {
            Herbivore,
            Carnivore,
            Scavenger
        }

        public Species Kind { get; }
        public int AgentIndex { get; } // index within species list (e.g., herbivores[i])
        public Genome Compound;        // Para GenAl esto es un solo genoma que uso para todo en seguidilla
        public float Fitness;          // agent-level fitness

        // Mapping from compound genome into each brain instance
        public struct Segment
        {
            public NeuralNetwork Brain;
            public int Offset;  
            public int Length;
        }

        public List<Segment> Segments { get; } = new List<Segment>(4);

        public AgentGenome(Species kind, int agentIndex, float[] flatWeights)
        {
            Kind = kind;
            AgentIndex = agentIndex;
            Compound = new Genome(flatWeights);
            Fitness = 0f;
        }

        public void ApplyToBrains()
        {
            if (Compound?.genome == null) return;
            foreach (var seg in Segments)
            {
                if (seg.Brain == null || seg.Length <= 0) continue;
                var slice = new float[seg.Length];
                Array.Copy(Compound.genome, seg.Offset, slice, 0, seg.Length);
                seg.Brain.SetWeights(slice);
            }
        }

        public static float[] ConcatWeights(params NeuralNetwork[] brains)
        {
            int total = 0;
            foreach (NeuralNetwork b in brains)
            {
                if (b == null) continue;
                total += b.totalWeightsCount;
            }
            float[] flat = new float[total];
            int off = 0;
            foreach (NeuralNetwork b in brains)
            {
                if (b == null) continue;
                float[] weights = b.GetWeights();
                if (weights == null) continue;
                Array.Copy(weights, 0, flat, off, weights.Length);
                off += weights.Length;
            }
            return flat;
        }

        public static List<Segment> DescribeSegments(params NeuralNetwork[] brains)
        {
            var result = new List<Segment>(brains?.Length ?? 0);
            int off = 0;
            foreach (var b in brains)
            {
                if (b == null) continue;
                int len = b.totalWeightsCount;
                result.Add(new Segment
                {
                    Brain = b,
                    Offset = off,
                    Length = len
                });
                off += len;
            }
            return result;
        }
    }
}