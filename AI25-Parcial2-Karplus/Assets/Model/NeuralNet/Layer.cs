using System;

public class LayerBS
{
    // weights[neuron, inputIndex]
    public float[,] weight;

    public LayerBS(int neuronCount, int inputsCount)
    {
        weight = new float[neuronCount, inputsCount];
    }

    public void FillRandom(float min = -1f, float max = 1f, int seed = 0)
    {
        var rnd = (seed == 0) ? new Random() : new Random(seed);
        for (int i = 0; i < weight.GetLength(0); i++)
            for (int j = 0; j < weight.GetLength(1); j++)
                weight[i, j] = (float)(min + rnd.NextDouble() * (max - min));
    }
}