using KarplusParcial1.FSM.Core;
using KarplusParcial1.Graph.Core;
using System.Collections.Generic;
using KarplusParcial1.RTSElements;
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
    Vector2Int mapSize = new Vector2Int(0, 0);

    public override BehaviourActions GetOnEnterBehaviours(params object[] parameters)
    {
        BehaviourActions behaviourActions = new BehaviourActions();
        brain = parameters != null && parameters.Length > 0 ? parameters[0] as Brainframe : null;
        graphPos = parameters != null && parameters.Length > 1 ? parameters[1] as Node<Vector2Int> : null;
        nearbyFood = parameters != null && parameters.Length > 2 ? parameters[2] as List<Vector2Int> : new List<Vector2Int>();
        onMove = parameters != null && parameters.Length > 3 ? parameters[3] as Action<Vector2Int> : null;
        nearestFood = parameters != null && parameters.Length > 4 ? parameters[4] as Food : null;
        mapSize = parameters != null && parameters.Length > 5 ? (Vector2Int)parameters[5] : mapSize;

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
        // allow tick-time override of mapSize if provided
        if (parameters != null && parameters.Length > 2 && parameters[2] is Vector2Int)
        {
            mapSize = (Vector2Int)parameters[2];
        }

        // Run movement logic on the main thread so we can safely update graph position / call onMove (SetPosition).
        behaviourActions.AddMainThreadableBehaviour(0, () =>
        { 
            var b = (paramBrain ?? brain);
            if (b == null) return;

            var outputs = b.GetOutputs();
            if (outputs == null || outputs.Length == 0)
            {
                Debug.LogWarning("[HerbMoveToFoodState] Brain outputs missing.");
                return;
            }

            // update thresholds from brain's sigmoid param (use active brain if available)
            moveUtil.positiveHalf = Neuron.Sigmoid(0.5f, b.p);
            moveUtil.negativeHalf = Neuron.Sigmoid(-0.5f, b.p);

            float out0 = outputs.Length > 0 ? outputs[0] : 0f;
            float out1 = outputs.Length > 1 ? outputs[1] : 0f;

            Debug.Log($"Outputs[0]: {out0}  Outputs[1]: {out1}");

            int movementPerTurn = 0;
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
                movementPerTurn = 1;
            }

            Debug.Log($"[HerbMoveToFoodState] movementPerTurn={movementPerTurn}");

            // Determine direction from second output and apply movement step-by-step.
            Vector2Int dir = moveUtil.GetDir(out1);

            // clamp bounds derived from mapSize (no wrap)
            int minX = 0;
            int minY = 0;
            int maxX = Math.Max(0, mapSize.x - 1);
            int maxY = Math.Max(0, mapSize.y - 1);

            for (int i = 0; i < movementPerTurn; i++)
            {
                if (graphPos == null) break;

                Vector2Int current = graphPos.GetCoordinate();
                Vector2Int newPos = new Vector2Int(current.x + dir.x, current.y + dir.y);
                Debug.Log("New Position: " + newPos);

                // clamp to map bounds
                newPos.x = Mathf.Clamp(newPos.x, minX, maxX);
                newPos.y = Mathf.Clamp(newPos.y, minY, maxY);

                Debug.Log("New Position after clamp: " + newPos);
                // call provided onMove (Herbivore.SetPosition) to update agent position and graph node
                onMove?.Invoke(newPos);

                // if movement hit a bound and direction would keep pushing out, stop further steps
                if ((newPos.x == minX && dir.x < 0) || (newPos.x == maxX && dir.x > 0) ||
                    (newPos.y == minY && dir.y < 0) || (newPos.y == maxY && dir.y > 0))
                {
                    break;
                }
            }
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

