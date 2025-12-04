using System;
using System.Collections.Generic;
using System.Text;

namespace IA_Library_MK2.NN
{
    public class Neuron
    {
        public float[] weights;
        private float bias;
        private float p;

        // Shared RNG to avoid identical seeds when creating many instances rapidly.
        private static readonly System.Random rng = new System.Random();
        private static readonly object rngLock = new object();

        public Neuron(int weightsCount, float bias, float p)
        {
            weights = new float[weightsCount];
            // Use lock because System.Random is not thread-safe
            lock (rngLock)
            {
                for (int i = 0; i < weights.Length; i++)
                {
                    weights[i] = (float)(rng.NextDouble() * 2 - 1); // -1..1
                }
            }

            this.bias = bias;
            this.p = p;
        }
        public int SetWeights(float[] newWeights, int fromId)
        {
            for (int i = 0; i < weights.Length; i++)
            {
                this.weights[i] = newWeights[i + fromId];
            }

            return fromId + weights.Length;
        }
        public float[] GetWeights()
        {
            return this.weights;
        }
    }
}
