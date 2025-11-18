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

        public Neuron(int weightsCount, float bias, float p)
        {
            Random random = new Random();

            weights = new float[weightsCount];
            for (int i = 0; i < weights.Length; i++)
            {
                weights[i] = (float)(random.NextDouble() * 2 - 1); //Lleva los pesos de 0:1 a -1:1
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
