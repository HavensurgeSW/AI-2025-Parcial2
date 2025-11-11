using UnityEngine;

public class SigmoidComponent : ECSComponent
{
    public float X;
    public SigmoidComponent(float x)
    {
        X = x;
    }
}

public class  BiasComponent : ECSComponent
{
    public float X;

    public BiasComponent(float x)
    {
        X = x;
    }
}
