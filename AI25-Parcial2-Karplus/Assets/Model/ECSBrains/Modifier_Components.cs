using UnityEngine;

public class SigmoidComponent : ECSComponent
{
    public float x;
    public SigmoidComponent(float X)
    {
        x = X;
    }
}

public class  BiasComponent : ECSComponent
{
    public float x;

    public BiasComponent(float X)
    {
        x = X;
    }
}
