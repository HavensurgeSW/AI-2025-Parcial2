using System.Collections.Generic;
using UnityEngine;

public class NeuralNetworkCOMPONENT : ECSComponent
{
    List<NeuronLayerCOMPONENT> layers = new List<NeuronLayerCOMPONENT>();
    int totalWeightsCount = 0;
    int inputsCount = 0;
    
    public int InputsCount
    {
        get { return inputsCount; }
    }
    
    public NeuralNetworkCOMPONENT(List<NeuronLayerCOMPONENT> layers, int totalWeightsCount, int inputsCount)
    {
        this.layers = layers;
        this.totalWeightsCount = totalWeightsCount;
        this.inputsCount = inputsCount;
    }    
}
