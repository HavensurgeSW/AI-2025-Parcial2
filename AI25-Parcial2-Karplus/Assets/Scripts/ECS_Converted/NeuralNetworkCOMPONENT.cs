using System.Collections.Generic;
using UnityEngine;

public class NeuralNetworkCOMPONENT : ECSComponent
{
    List<NeuronLayer> layers = new List<NeuronLayer>();
    int totalWeightsCount = 0;
    int inputsCount = 0;
    
    public int InputsCount
    {
        get { return inputsCount; }
    }
    
    public NeuralNetworkCOMPONENT()
    {
    
    }    
}
