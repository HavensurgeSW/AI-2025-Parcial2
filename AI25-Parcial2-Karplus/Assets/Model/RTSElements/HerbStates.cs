using KarplusParcial1.FSM.Core;
using Model.NeuralNet;
using UnityEngine;
public class HerbMoveToTarget : State
{
    public override BehaviourActions GetOnTickBehaviours(params object[] parameters)
    {

        NeuralNetwork brain = parameters[0] as NeuralNetwork;
        Genome genome = parameters[1] as Genome;
        float[] inputs = new float[brain.InputsCount];
        inputs = (float[])parameters[2];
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
