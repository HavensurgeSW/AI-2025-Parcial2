using System;
using System.Collections.Generic;
using System.Text;

namespace IA_Library_MK2.NN
{
    public class NeuronLayer
    {
        public Neuron[] neurons;
        public float[] outputs;
        public int totalWeights = 0;
        public int inputsCount = 0;
        private float bias = 1.0f;
        private float p = 0.5f;

        public int NeuronsCount
        {
            get { return neurons.Length; }
        }

        public int InputsCount
        {
            get { return inputsCount; }
        }

        public int OutputsCount
        {
            get { return outputs.Length; }
        }

        public NeuronLayer(int inputsCount, int neuronsCount, float bias, float p)
        {
            this.inputsCount = inputsCount;
            this.bias = bias;
            this.p = p;

            SetNeuronsCount(neuronsCount);
        }

        void SetNeuronsCount(int neuronsCount)
        {
            neurons = new Neuron[neuronsCount];

            for (int i = 0; i < neurons.Length; i++)
            {
                neurons[i] = new Neuron(inputsCount, bias, p);
                totalWeights += inputsCount;
            }

            outputs = new float[neurons.Length];
        }

        public float[] GetWeights()
        {
            float[] weights = new float[totalWeights];
            int id = 0;

            for (int i = 0; i < neurons.Length; i++)
            {
                float[] ws = neurons[i].GetWeights();

                for (int j = 0; j < ws.Length; j++)
                {
                    weights[id] = ws[j];
                    id++;
                }
            }

            return weights;
        }
        public int SetWeights(float[] weights, int fromId)
        {
            for (int i = 0; i < neurons.Length; i++)
            {
                fromId = neurons[i].SetWeights(weights, fromId);
            }

            return fromId;
        }
    }
}
