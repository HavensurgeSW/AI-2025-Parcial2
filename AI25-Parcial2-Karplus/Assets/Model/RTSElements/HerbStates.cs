using KarplusParcial1.FSM.Core;
using KarplusParcial1.Graph.Core;
using System.Collections.Generic;
using UnityEngine;
using System;
using Model.NeuralNet;

public class HerbMoveToFoodState : State
{
    private Brainframe brain;
    Node<Vector2Int> graphPos;
    List<Vector2Int> nearbyFood;
    Action<Vector2Int> onMove;
    Food nearestFood;
    MoveUtil moveUtil = new MoveUtil();

    public override BehaviourActions GetOnEnterBehaviours(params object[] parameters)
    {
        BehaviourActions behaviourActions = new BehaviourActions();
        brain = parameters != null && parameters.Length > 0 ? parameters[0] as Brainframe : null;
        graphPos = parameters != null && parameters.Length > 1 ? parameters[1] as Node<Vector2Int> : null;
        nearbyFood = parameters != null && parameters.Length > 2 ? parameters[2] as List<Vector2Int> : new List<Vector2Int>();
        onMove = parameters != null && parameters.Length > 3 ? parameters[3] as Action<Vector2Int> : null;
        nearestFood = parameters != null && parameters.Length > 4 ? parameters[4] as Food : null;

        behaviourActions.AddMainThreadableBehaviour(0, () =>
        {
            brain?.SetActive(true);

            moveUtil = new MoveUtil();
            if (brain != null)
            {
                moveUtil.positiveHalf = Neuron.Sigmoid(0.5f, brain.p);
                moveUtil.negativeHalf = Neuron.Sigmoid(-0.5f, brain.p);
            }
        });

        return behaviourActions;
    }

    public override BehaviourActions GetOnTickBehaviours(params object[] parameters)
    {
        BehaviourActions behaviourActions = new BehaviourActions();

        // prefer to get the brain reference param (we pass it in onTickParameters)
        Brainframe paramBrain = parameters[0] as Brainframe;

        behaviourActions.AddMainThreadableBehaviour(0, () =>
        {
            // read the latest outputs from the brain entity (ECS has just been ticked)
            var outputs = (paramBrain ?? brain)?.GetOutputs();

            if (brain == null && paramBrain != null) brain = paramBrain;

            if (brain == null)
            {
                Debug.LogWarning("[HerbMoveToFoodState] brain is null");
                return;
            }

            if (outputs == null || outputs.Length == 0)
            {
                Debug.Log("[HerbMoveToFoodState] outputs null/empty");
                return;
            }

            moveUtil.positiveHalf = Neuron.Sigmoid(0.5f, brain.p);
            moveUtil.negativeHalf = Neuron.Sigmoid(-0.5f, brain.p);

            Debug.Log("Outputs[0]: " + outputs[0]);

            int movementPerTurn = 0;
            float out0 = outputs[0];

            if (out0 > moveUtil.positiveHalf)
            {
                movementPerTurn = 3;
            }
            else if (out0 > 0)
            {
                movementPerTurn = 2;
            }
            else if (out0 > moveUtil.negativeHalf)
            {
                movementPerTurn = 1;
            }
            else
            {
                movementPerTurn = 0;
            }

            Debug.Log($"[HerbMoveToFoodState] movementPerTurn={movementPerTurn}");
        });

        behaviourActions.SetTransitionBehaviour(() =>
        {
        });

        return behaviourActions;
    }

    public override BehaviourActions GetOnExitBehaviours(params object[] parameters)
    {
        BehaviourActions behaviourActions = new BehaviourActions();
        brain = parameters != null && parameters.Length > 0 ? parameters[0] as Brainframe : brain;
        behaviourActions.AddMainThreadableBehaviour(0, () =>
        {
            brain?.SetActive(false);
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

public class MoveUtil {
    //Vector2Int graphPos;
    //Brainframe brain;
    public float positiveHalf;
    public float negativeHalf;
        
    public Vector2Int GetDir(float x)
    {
        Vector2Int dir = new Vector2Int();
        if (x > positiveHalf)
        {
            dir = new Vector2Int(1, 0);
        }
        else if (x < positiveHalf && x > 0)
        {
            dir = new Vector2Int(-1, 0);
        }
        else if (x < 0 && x < negativeHalf)
        {
            dir = new Vector2Int(0, 1);
        }
        else if (x < negativeHalf)
        {
            dir = new Vector2Int(0, -1);
        }

        return dir;
    }
}
