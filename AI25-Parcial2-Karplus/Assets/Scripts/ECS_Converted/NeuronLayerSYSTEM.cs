using System.Collections.Generic;
using System.Threading.Tasks;

public class NeuronLayerSYSTEM : ECSSystem
{
    private ParallelOptions parallelOptions;

    private IDictionary<uint, NeuronLayerCOMPONENT> NeuralComponents;
    private IEnumerable<uint> queryedEntities;

    public override void Initialize()
    {
        parallelOptions = new ParallelOptions { MaxDegreeOfParallelism = 32 };
    }

    protected override void PreExecute(float deltaTime)
    {
        NeuralComponents ??= ECSManager.GetComponents<NeuronLayerCOMPONENT>();
        queryedEntities ??= ECSManager.GetEntitiesWhitComponentTypes(typeof(NeuronLayerCOMPONENT));
    }

    protected override void Execute(float deltaTime)
    {
        Parallel.ForEach(queryedEntities, parallelOptions, i =>
        {
            //positionComponents[i].X += velocityComponents[i].directionX * velocityComponents[i].velocity * deltaTime;

        });
    }

    protected override void PostExecute(float deltaTime)
    {
    } 

    void SetNeuronsCount(int neuronsCount)
    {
        NeuralComponents[0].neurons = new Neuron[neuronsCount];

        for (int i = 0; i < neurons.Length; i++)
        {
            neurons[i] = new Neuron(inputsCount + 1, bias, p);
            totalWeights += inputsCount + 1;
        }

        outputs = new float[neurons.Length];
    }

    public int SetWeights(float[] weights, int fromId)
    {
        for (int i = 0; i < neurons.Length; i++)
        {
            fromId = neurons[i].SetWeights(weights, fromId);
        }

        return fromId;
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

    public float[] Synapsis(float[] inputs)
    {
        for (int j = 0; j < neurons.Length; j++)
        {
            outputs[j] = neurons[j].Synapsis(inputs);
        }

        return outputs;
    }
}
