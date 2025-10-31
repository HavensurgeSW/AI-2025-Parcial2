using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public class NeuralNetworkSYSTEM : ECSSystem
{
    private ParallelOptions parallelOptions;

    private IDictionary<uint, NeuralNetworkCOMPONENT> NeuralComponents;
    private IEnumerable<uint> queryedEntities;

    public override void Initialize()
    {
        parallelOptions = new ParallelOptions { MaxDegreeOfParallelism = 32 };
    }

    protected override void PreExecute(float deltaTime)
    {
        NeuralComponents ??= ECSManager.GetComponents<NeuralNetworkCOMPONENT>();
        queryedEntities ??= ECSManager.GetEntitiesWhitComponentTypes(typeof(NeuralNetworkCOMPONENT));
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
}
