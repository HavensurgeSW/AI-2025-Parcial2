using UnityEngine;
using IA_Library_MK2.Entities;
using IA_Library_MK2.NN;
using IA_Library_MK2.Grid;
using IA_Library_MK2;


public class Carnivore : AI_Agent
{

    public NeuralNetwork moveBrain;
    public NeuralNetwork eatBrain;

    public Carnivore(Simulation sm, MKGrid grid, NeuralNetwork stateBrain, NeuralNetwork moveBrain, NeuralNetwork eatBrain) : base(sm, grid, stateBrain)
    {

    }
    public override void ApplyFitness()
    {
        throw new System.NotImplementedException();
    }

    public override void ChooseNextState(float[] outputs)
    {
        throw new System.NotImplementedException();
    }

    public override MKUtil.Vector2 GetNearestFoodPosition()
    {
        throw new System.NotImplementedException();
    }

    public override void MoveTo(MKUtil.Vector2 direction)
    {
        throw new System.NotImplementedException();
    }

    public override void Reset()
    {
        throw new System.NotImplementedException();
    }

    public override void SetBrain(Genome genome, NeuralNetwork brain)
    {
        throw new System.NotImplementedException();
    }

    public override void SetEatState(bool state)
    {
        throw new System.NotImplementedException();
    }

    public override void SettingBrainUpdate(float deltaTime)
    {
        throw new System.NotImplementedException();
    }

    public override void Update(float deltaTime)
    {
        throw new System.NotImplementedException();
    }
}
