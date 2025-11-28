using System;
using System.Collections.Generic;
using System.Text;

namespace IA_Library_MK2.ECS
{
    public class Layer
    {
        public int neuronCount;
        public float[,] weights;

        public Layer(int neuronCount, float[,] weights)
        {
            this.neuronCount = neuronCount;
            this.weights = weights;
        }

        public Layer(int neuronCount)
        {
            this.neuronCount = neuronCount;
        }
    }

    public class InputLayerComponent : ECSComponent
    {
        public Layer layer;
        public int inputCount;

        public InputLayerComponent(Layer layer)
        {
            this.layer = layer;
        }
    }

    public class HiddenLayerComponent : ECSComponent
    {
        public Layer[] hiddenLayers;
        public int HiggestLayerSize = 0;

        public HiddenLayerComponent(Layer[] hiddenLayers)
        {
            this.hiddenLayers = hiddenLayers;
            SetHighestLayerSize();
        }

        public void SetHighestLayerSize()
        {
            foreach (var layer in this.hiddenLayers)
            {
                if (layer.neuronCount < HiggestLayerSize)
                {
                    HiggestLayerSize = layer.neuronCount;
                }
            }
        }
    }

    public class OutputLayerComponent : ECSComponent
    {
        public Layer layer;

        public OutputLayerComponent(Layer layer)
        {
            this.layer = layer;
        }
    }

    public class OutputComponent : ECSComponent
    {
        public float[] output;

        public OutputComponent(float[] output)
        {
            this.output = output;
        }
    }

    public class InputComponent : ECSComponent
    {
        public float[] inputs;
        public int size;

        public InputComponent(float[] inputs, int size)
        {
            this.inputs = inputs;
            this.size = size;
        }
    }

    public class SigmoidComponent : ECSComponent
    {
        public float sigmoid;
        public SigmoidComponent(float sigmoid)
        {
            this.sigmoid = sigmoid;
        }
    }

    public class BiasComponent : ECSComponent
    {
        public float bias;
        public BiasComponent(float bias)
        {
            this.bias = bias;
        }
    }
    public class ActiveComponent : ECSComponent
    {
        public bool active;
        public ActiveComponent(bool active)
        {
            this.active = active;
        }
    }
}
