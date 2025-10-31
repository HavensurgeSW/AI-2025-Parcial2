using UnityEngine;

public class NeuronLayerCOMPONENT : ECSComponent
{
    public Neuron[] neurons;
    public float[] outputs;
    public int totalWeights = 0;
    public int inputsCount = 0;
    public float bias = 1;
    public float p = 0.5f;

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

    public NeuronLayerCOMPONENT(Neuron[] neurons,float[] outputs, int inputsCount, int neuronsCount, float bias, float p)
    {
        this.neurons = neurons;
        this.outputs = outputs;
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
            neurons[i] = new Neuron(inputsCount + 1, bias, p);
            totalWeights += inputsCount + 1;
        }

        outputs = new float[neurons.Length];
    }
}
