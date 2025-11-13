using Codice.Client.BaseCommands;
using UnityEngine;

public abstract class LayerComponent : ECSComponent
{

}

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

public class InputLayerComponent : LayerComponent
{
    public Layer layer;
    public int inputCount;

    public InputLayerComponent(Layer layer)
    {
        this.layer = layer;
    }
}

public class HiddenLayerComponent : LayerComponent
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
        int max = 0;
        foreach (var layer in this.hiddenLayers)
        {
            if (layer != null && layer.neuronCount > max)
            {
                max = layer.neuronCount;
            }
        }

        HiggestLayerSize = max;
    }
}

public class OutputLayerComponent : LayerComponent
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
