using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

public class Brain_System
{
    private ParallelOptions parallelOptions;

    private IDictionary<uint, InputLayerComponent> inputLayerComponent;
    private IDictionary<uint, HiddenLayerComponent> hiddenLayerComponent;
    private IDictionary<uint, OutputLayerComponent> outputLayerComponent;

    private IDictionary<uint, BiasComponent> biasComponent;
    private IDictionary<uint, SigmoidComponent> sigmoidComponent;

    private IDictionary<uint, OutputComponent> outputComponent;
    private IDictionary<uint, InputComponent> inputComponent;

    private IEnumerable<uint> activeEntities;
}
