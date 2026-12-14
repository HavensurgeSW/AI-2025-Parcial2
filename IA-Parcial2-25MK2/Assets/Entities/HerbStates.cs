using MKFinal.FSM.Core;
using MKFinal.World;
using IA_Library_MK2.Grid;
using IA_Library_MK2.NN;
using MKUtil;
using System;
using System.Diagnostics;

namespace IA_Library_MK2.Entities
{
    public class HerbMoveToFood : State
    {
        NeuralNetwork brain;
        float positiveHalf;
        float negativeHalf;
        MoveUtil moveUtil = new MoveUtil();
        float previousDistance;

        public override BehaviourActions GetOnEnterBehaviours(params object[] parameters)
        {
            brain = parameters[0] as NeuralNetwork;
            Simulation sim = parameters.Length > 1 ? parameters[1] as Simulation : null;

            positiveHalf = 0.5f;
            negativeHalf = -0.5f;
            previousDistance = float.PositiveInfinity;

            sim?.SetBrainActive(brain, true);
            return default;
        }

        public override BehaviourActions GetOnTickBehaviours(params object[] parameters)
        {
            float[] outputs = parameters[0] as float[];
            Vector2 position = (Vector2)parameters[1];
            Vector2 nearFoodPos = (Vector2)parameters[2];
            Action<Vector2> onMove = parameters[3] as Action<Vector2>;
            Action askForTransition = parameters[4] as Action;
            ResourceNode resource = parameters[5] as ResourceNode;
            Vector2 mapSize = (Vector2)parameters[6];
            Herbivore herb = parameters.Length > 7 ? parameters[7] as Herbivore : null;

            BehaviourActions behaviour = new BehaviourActions();
            behaviour.AddMultiThreadableBehaviour(0, () =>
            {
                if (position.x == nearFoodPos.x &&
                    position.y == nearFoodPos.y)
                {
                    askForTransition?.Invoke();
                    return;
                }

                positiveHalf = 0.5f;
                negativeHalf = -0.5f;

                if (previousDistance == float.PositiveInfinity)
                    previousDistance = MKMath.GetLinearDistanceFrom(position, nearFoodPos);

                int movementPerTurn = 0;
                if (outputs[0] > positiveHalf)
                    movementPerTurn = 3;
                else if (outputs[0] > 0)
                    movementPerTurn = 2;
                else if (outputs[0] > negativeHalf)
                    movementPerTurn = 1;

                float aux = -1;
                int auxResult = 0;
                for (int i = 1; i < outputs.Length; i++)
                {
                    if (outputs[i] > aux)
                    {
                        aux = outputs[i];
                        auxResult = i;
                    }
                }

                Vector2 dir = moveUtil.GetDirOnOutput(auxResult);

                int minX = 0;
                int minY = 0;
                int maxX = Math.Max(0, mapSize.x - 1);
                int maxY = Math.Max(0, mapSize.y - 1);

                for (int i = 0; i < movementPerTurn; i++)
                {
                    Vector2 previousPosition = position;
                    Vector2 newPos = new Vector2(position.x + dir.x, position.y + dir.y);
                    newPos.x = MKMath.Clamp(newPos.x, minX, maxX);
                    newPos.y = MKMath.Clamp(newPos.y, minY, maxY);

                    onMove?.Invoke(dir);

                    if (herb != null)
                    {
                        position = herb.position;

                        if (position.x == previousPosition.x &&
                            position.y == previousPosition.y)
                        {
                            brain.fitnessReward -= 10f;
                            brain.fitnessMultiplier = Math.Max(
                                0f,
                                brain.fitnessMultiplier - 0.5f);
                            break;
                        }
                    }
                    else
                    {
                        position = newPos;
                    }

                    if ((position.x == minX && dir.x < 0) ||
                        (position.x == maxX && dir.x > 0) ||
                        (position.y == minY && dir.y < 0) ||
                        (position.y == maxY && dir.y > 0))
                    {
                        brain.fitnessReward -= 10f;
                        brain.fitnessMultiplier -= 0.5f;
                        break;
                    }

                    float distanceFromPlant =
                        MKMath.GetLinearDistanceFrom(position, nearFoodPos);
                    float delta = previousDistance - distanceFromPlant;

                    if (delta > 0f)
                    {
                        brain.fitnessReward += 10f;
                        brain.fitnessMultiplier += 0.1f;
                    }
                    else if (delta < 0f)
                    {
                        brain.fitnessMultiplier -= 0.05f;
                        if (brain.fitnessMultiplier < 0f)
                            brain.fitnessMultiplier = 0f;
                    }

                    float currentPotential = GetFoodPotential(distanceFromPlant);
                    float previousPotential = GetFoodPotential(previousDistance);

                    brain.fitnessReward += currentPotential - previousPotential;
                    previousDistance = distanceFromPlant;

                    if (position.x == nearFoodPos.x &&
                        position.y == nearFoodPos.y)
                    {
                        askForTransition?.Invoke();
                        break;
                    }
                }
            });
            return behaviour;
        }

        public override BehaviourActions GetOnExitBehaviours(params object[] parameters)
        {
            Simulation sim = parameters.Length > 1 ? parameters[1] as Simulation : null;
         
            BehaviourActions behaviourActions = new BehaviourActions();
            behaviourActions.AddMultiThreadableBehaviour(0, () =>
            {
                sim?.SetBrainActive(brain, false);
            });
            behaviourActions.SetTransitionBehaviour(() =>
            {
            });
            return behaviourActions;
        }

        private float GetFoodPotential(float distance)
        {
            if (distance > 5f)
                return -distance;

            return -5f + ((5f - distance) * 50f);
        }
    }

    public class HerbEating : State
    {
    private const float SuccessfulEatingReward = 1000f;
    private NeuralNetwork brain;

    public override BehaviourActions GetOnEnterBehaviours(params object[] parameters)
    {
        brain = parameters[0] as NeuralNetwork;
        Simulation simulation = parameters.Length > 1 ? parameters[1] as Simulation : null;
        simulation?.SetBrainActive(brain, true);
        return default;
    }

    public override BehaviourActions GetOnTickBehaviours(params object[] parameters)
    {
        float[] outputs = parameters[0] as float[];
        Vector2 position = (Vector2)parameters[1];
        Vector2 resourcePosition = (Vector2)parameters[2];
        ResourceNode resource = parameters[3] as ResourceNode;
        Action askForTransition = parameters.Length > 4 ? parameters[4] as Action : null;
        Herbivore herbivore = parameters.Length > 5 ? parameters[5] as Herbivore : null;

        BehaviourActions behaviour = new BehaviourActions();
        behaviour.AddMultiThreadableBehaviour(0, () =>
        {
            if (herbivore == null || brain == null)
                return;

            if (resource == null || !resource.IsDepleted)
            {
                herbivore.ReturnToResourceSearch();
                return;
            }

            if (!ReferenceEquals(herbivore.currentResourceBeingHarvested, resource))
            {
                herbivore.currentResourceBeingHarvested = resource;

                if (position.x != resourcePosition.x ||
                    position.y != resourcePosition.y)
                {
                    herbivore.ReturnToResourceSearch();
                    return;
                }
            }

            if (herbivore.hasEaten)
            {
                askForTransition?.Invoke();
                return;
            }

            if (outputs == null ||
                outputs.Length == 0 ||
                outputs[0] < 0f ||
                position.x != resourcePosition.x ||
                position.y != resourcePosition.y)
            {
                return;
            }

            herbivore.hasEaten = true;
            herbivore.canRepoduce = true;
            herbivore.movedAfterEatingRewarded = false;
            brain.fitnessReward += SuccessfulEatingReward;
            askForTransition?.Invoke();
        });

        return behaviour;
    }

    public override BehaviourActions GetOnExitBehaviours(params object[] parameters)
    {
        Simulation simulation = parameters.Length > 1 ? parameters[1] as Simulation : null;
        simulation?.SetBrainActive(brain, false);
        return default;
    }
}

    public class HerbEscape : State
    {
        NeuralNetwork brain;
        float positiveHalf;
        float negativeHalf;
        MoveUtil moveUtil = new MoveUtil();
        float previousDistance;

        public override BehaviourActions GetOnEnterBehaviours(params object[] parameters)
        {
            brain = parameters[0] as NeuralNetwork;
            Simulation sim = parameters.Length > 1 ? parameters[1] as Simulation : null;

            positiveHalf = 0.5f;
            negativeHalf = -0.5f;
            previousDistance = float.PositiveInfinity;

            sim?.SetBrainActive(brain, true);
            return default;
        }

        public override BehaviourActions GetOnTickBehaviours(params object[] parameters)
        {
            float[] outputs = parameters[0] as float[];
            Vector2 position = (Vector2)parameters[1];
            Vector2 nearEnemyPos = (Vector2)parameters[2];
            var onMove = parameters[3] as Action<Vector2>;
            Action askForTransition = parameters.Length > 4 ? parameters[4] as Action : null;
            Vector2 mapSize = parameters.Length > 5 ? (Vector2)parameters[5] : new Vector2(0, 0);

            BehaviourActions behaviour = new BehaviourActions();
            behaviour.AddMultiThreadableBehaviour(0, () =>
            {

                if (previousDistance == float.PositiveInfinity)
                    previousDistance = MKMath.GetLinearDistanceFrom(position, nearEnemyPos);

                int movementPerTurn = 0;
                if (outputs[0] > positiveHalf) movementPerTurn = 3;
                else if (outputs[0] > 0) movementPerTurn = 2;
                else if (outputs[0] > negativeHalf) movementPerTurn = 1;

                float aux = -1;
                int auxResult = 0;
                for (int i = 1; i < outputs.Length - 1; i++)
                {
                    if (outputs[i] > aux)
                    {
                        aux = outputs[i];
                        auxResult = i;
                    }
                }

                Vector2 dir = moveUtil.GetDirOnOutput(auxResult);

                int minX = 0, minY = 0;
                int maxX = Math.Max(0, mapSize.x - 1);
                int maxY = Math.Max(0, mapSize.y - 1);

                for (int i = 0; i < movementPerTurn; i++)
                {
                    Vector2 newPos = new Vector2(position.x + dir.x, position.y + dir.y);
                    newPos.x = MKMath.Clamp(newPos.x, minX, maxX);
                    newPos.y = MKMath.Clamp(newPos.y, minY, maxY);

                    onMove?.Invoke(dir);
                    position = newPos;

                    if ((newPos.x == minX && dir.x < 0) || (newPos.x == maxX && dir.x > 0) ||
                        (newPos.y == minY && dir.y < 0) || (newPos.y == maxY && dir.y > 0))
                    {
                        brain.fitnessReward -= 10.0f;
                        brain.fitnessMultiplier -= 0.5f;
                        break;
                    }
                }

                float distance = MKMath.GetLinearDistanceFrom(position, nearEnemyPos);

                if (distance > previousDistance)
                {
                    brain.fitnessReward += 20;
                    brain.fitnessMultiplier += 0.10f;
                    askForTransition?.Invoke();
                }
                else
                {
                    brain.fitnessMultiplier -= 0.15f;
                }
                previousDistance = distance;
            });
            return behaviour;
        }

        public override BehaviourActions GetOnExitBehaviours(params object[] parameters)
        {
            Simulation sim = parameters.Length > 1 ? parameters[1] as Simulation : null;
            BehaviourActions behaviourActions = new BehaviourActions();
            behaviourActions.AddMainThreadableBehaviour(0, () =>
            {
            sim?.SetBrainActive(brain, false);  
            });
            behaviourActions.SetTransitionBehaviour(() =>
            {
            });
            return behaviourActions;
        }
    }
    public class HerbDead : State
    {
        public override BehaviourActions GetOnEnterBehaviours(params object[] parameters)
        {
            BehaviourActions behaviour = new BehaviourActions();
            return behaviour;
        }
        public override BehaviourActions GetOnTickBehaviours(params object[] parameters)
        {
            BehaviourActions behaviour = new BehaviourActions();
            return behaviour;
        }

        public override BehaviourActions GetOnExitBehaviours(params object[] parameters)
        {
            BehaviourActions behaviour = new BehaviourActions();
            return behaviour;
        }

    }
}
