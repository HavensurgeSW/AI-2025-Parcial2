using System;
using System.Collections.Generic;
using System.Text;

namespace IA_Library_MK2.NN
{
    public class BrainModel
    {
        private int inputsCount;
        private int[] hiddenLayer;
        private int outputsCount;

        private float bias;
        private float sigmoid;
        public BrainModel(int inputsCount, int[] hiddenLayer, int outputsCount, float bias, float sigmoid)
        {
            this.inputsCount = inputsCount;
            this.hiddenLayer = hiddenLayer;
            this.outputsCount = outputsCount;
            this.bias = bias;
            this.sigmoid = sigmoid;
        }

        public NeuralNetwork CreateBrain()
        {
            return NeuralNetwork.CreateBrain(inputsCount, hiddenLayer, outputsCount, bias, sigmoid);  
        }
    }

}
