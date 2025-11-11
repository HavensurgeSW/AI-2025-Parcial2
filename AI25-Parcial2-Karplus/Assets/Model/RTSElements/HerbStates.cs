using KarplusParcial1.FSM.Core;
using Model.NeuralNet;
using System.Collections.Generic;
using UnityEngine;
public class HerbMoveToFoodState : State
{
    List<Vector2> nearEnemyPositions = new List<Vector2>();
    private float previousDistance;

    public override BehaviourActions GetOnEnterBehaviours(params object[] parameters)
    {
        NeuralNetwork brain = parameters[0] as NeuralNetwork;
        //dividing outputs in 4ths
        float positiveHalved = Neuron.Sigmoid(0.5f, 0.5f); //HARDCODEADO HASTA REFACTORIZAR ECS
        float negativeHalved = Neuron.Sigmoid(-0.5f, 0.5f);
        return default;
    }
    public override BehaviourActions GetOnTickBehaviours(params object[] parameters)
    {
        Genome genome = parameters[1] as Genome;
        //float[] inputs = new float[brain.InputsCount];
        //inputs = (float[])parameters[2];
        int fitness = (int)parameters[3];


        BehaviourActions behaviourActions = new BehaviourActions();
        behaviourActions.AddMultiThreadableBehaviour(0, () =>
        {
            
        });

        behaviourActions.SetTransitionBehaviour(() =>
        {
            
        });

        return behaviourActions;
    }
}

public class HerbEating : State
{
    public override BehaviourActions GetOnTickBehaviours(params object[] parameters)
    {


        BehaviourActions behaviourActions = new BehaviourActions();


        behaviourActions.AddMainThreadableBehaviour(0, () =>
        {

        });

        behaviourActions.SetTransitionBehaviour(() =>
        {

        });

        return behaviourActions;
    }
}
public class HerbFleeing : State
{
    public override BehaviourActions GetOnTickBehaviours(params object[] parameters)
    {


        BehaviourActions behaviourActions = new BehaviourActions();


        behaviourActions.AddMainThreadableBehaviour(0, () =>
        {

        });

        behaviourActions.SetTransitionBehaviour(() =>
        {

        });

        return behaviourActions;
    }
}


public class HerbIdle : State
{
    public override BehaviourActions GetOnTickBehaviours(params object[] parameters)
    {


        BehaviourActions behaviourActions = new BehaviourActions();


        behaviourActions.AddMainThreadableBehaviour(0, () =>
        {

        });

        behaviourActions.SetTransitionBehaviour(() =>
        {
                        
        });

        return behaviourActions;
    }
}
