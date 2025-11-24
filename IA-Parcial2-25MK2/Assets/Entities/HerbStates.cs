using IA_Library_MK2.FSM;
using IA_Library_MK2.Grid;
using IA_Library_MK2.NN;
using MKUtil;
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine.Rendering;

namespace IA_Library_MK2.Entities
{
    public class HerbMoveToFood : State
    {
        NeuralNetwork brain;
        float positiveHalf;
        float negativeHalf;
        MoveUtil moveUtil = new MoveUtil();
        float previousDistance;

        public override BehavioursActions GetOnEnterBehaviour(params object[] parameters)
        {
            brain = parameters[0] as NeuralNetwork;
            Simulation sim = parameters.Length > 1 ? parameters[1] as Simulation : null;

            positiveHalf = 0.5f;
            negativeHalf = -0.5f;
            previousDistance = float.PositiveInfinity;

            sim?.SetBrainActive(brain, true);
            return default;
        }

        public override BehavioursActions GetTickBehaviour(params object[] parameters)
        {
            float[] outputs = parameters[0] as float[];
            Vector2 position = (Vector2)parameters[1];
            Vector2 nearFoodPos = (Vector2)parameters[2];
            var onMove = parameters[3] as Action<Vector2>;
            Plant plant = parameters[4] as Plant;
            Vector2 mapSize = (Vector2)parameters[5];
            Action onAte = parameters[6] as Action;

            BehavioursActions behaviour = new BehavioursActions();
            behaviour.AddMultitreadableBehaviours(0, () =>
            {
                int movementPerTurn = 0;
                if (outputs[0] > positiveHalf) movementPerTurn = 3;
                else if (outputs[0] > 0) movementPerTurn = 2;
                else if (outputs[0] > negativeHalf) movementPerTurn = 1;
                else movementPerTurn = 0;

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
                    Vector2 newPos = new Vector2(position.x + dir.x, position.y + dir.y);
                    newPos.x = MKMath.Clamp(newPos.x, minX, maxX);
                    newPos.y = MKMath.Clamp(newPos.y, minY, maxY);

                    onMove?.Invoke(dir);

                    if ((newPos.x == minX && dir.x < 0) || (newPos.x == maxX && dir.x > 0) ||
                        (newPos.y == minY && dir.y < 0) || (newPos.y == maxY && dir.y > 0))
                    {
                        brain.fitnessReward -= 1f;
                        break;
                    }

                    float distanceFromPlant = MKMath.GetLinearDistanceFrom(newPos, nearFoodPos);

                    if (previousDistance == float.PositiveInfinity)
                        previousDistance = MKMath.GetLinearDistanceFrom(position, nearFoodPos);

                    float delta = previousDistance - distanceFromPlant;

                    brain.fitnessReward += delta * 5f;

                    if (Math.Abs(delta) < 0.001f)
                        brain.fitnessReward -= 0.5f;

                    int remainingDx = Math.Abs(nearFoodPos.x - newPos.x);
                    int remainingDy = Math.Abs(nearFoodPos.y - newPos.y);
                    if (remainingDx > 0 && dir.x == 0) brain.fitnessReward -= 0.3f;
                    if (remainingDy > 0 && dir.y == 0) brain.fitnessReward -= 0.5f;

                    previousDistance = distanceFromPlant;

                    if (newPos.x == nearFoodPos.x && newPos.y == nearFoodPos.y)
                    {
                        brain.fitnessReward += 20f / (1 + i);
                        plant.Die();
                        onAte?.Invoke();
                        break;
                    }
                }

                brain.fitnessReward -= 0.25f;
            });
            return behaviour;
        }

        public override BehavioursActions GetOnExitBehaviour(params object[] parameters)
        {
            Simulation sim = parameters.Length > 1 ? parameters[1] as Simulation : null;
            sim?.SetBrainActive(brain, false);
            return default;
        }
    }

    public class HerbEating : State
    {
        NeuralNetwork brain;

        public override BehavioursActions GetOnEnterBehaviour(params object[] parameters)
        {
            brain = parameters[0] as NeuralNetwork;
            Simulation sim = parameters.Length > 1 ? parameters[1] as Simulation : null;
            sim?.SetBrainActive(brain, true);
            return default;
        }

        public override BehavioursActions GetTickBehaviour(params object[] parameters)
        {
            float[] outputs = parameters[0] as float[];
            Vector2 position = (Vector2)parameters[1];
            Vector2 nearFoodPos = (Vector2)parameters[2];
            bool hasEatenEnoughFood = (bool)parameters[3];
            int eatingCounter = (int)parameters[4];
            Plant plant = parameters[5] as Plant;
            Action<bool> onHasEatenEnoughFood = parameters[6] as Action<bool>;
            Action<int> onEaten = parameters[7] as Action<int>;
            int maxEating = (int)parameters[8];

            BehavioursActions behaviour = new BehavioursActions();
            behaviour.AddMultitreadableBehaviours(0, () =>
            {
                if (outputs[0] >= 0f)
                {
                    if (position.x == nearFoodPos.x && position.y == nearFoodPos.y && !hasEatenEnoughFood && !plant.isDepleted)
                    {
                        plant.Eat(1);
                        onEaten(++eatingCounter);
                        brain.fitnessReward += 20;
                        if (eatingCounter == maxEating)
                        {
                            brain.fitnessReward += 30;
                            onHasEatenEnoughFood(true);
                        }
                    }
                    else if (hasEatenEnoughFood || (position.x != nearFoodPos.x && position.y == nearFoodPos.y))
                    {
                        brain.fitnessMultiplier -= 0.05f;
                    }
                }
                else
                {
                    if (position.x != nearFoodPos.x && position.y == nearFoodPos.y && !hasEatenEnoughFood)
                    {
                        brain.fitnessMultiplier -= 0.05f;
                    }
                    else if (hasEatenEnoughFood)
                    {
                        brain.fitnessMultiplier += 0.10f;
                    }
                }
            });
            return behaviour;
        }

        public override BehavioursActions GetOnExitBehaviour(params object[] parameters)
        {
            Simulation sim = parameters.Length > 1 ? parameters[1] as Simulation : null;
            sim?.SetBrainActive(brain, false);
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

        public override BehavioursActions GetOnEnterBehaviour(params object[] parameters)
        {
            brain = parameters[0] as NeuralNetwork;
            Simulation sim = parameters.Length > 1 ? parameters[1] as Simulation : null;

            positiveHalf = 0.5f;
            negativeHalf = -0.5f;
            previousDistance = float.PositiveInfinity;

            sim?.SetBrainActive(brain, true);
            return default;
        }

        public override BehavioursActions GetTickBehaviour(params object[] parameters)
        {
            float[] outputs = parameters[0] as float[];
            Vector2 position = (Vector2)parameters[1];
            Vector2 nearEnemyPos = (Vector2)parameters[2];
            var onMove = parameters[3] as Action<Vector2>;

            BehavioursActions behaviour = new BehavioursActions();
            behaviour.AddMultitreadableBehaviours(0, () =>
            {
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
                for (int i = 0; i < movementPerTurn; i++)
                {
                    onMove?.Invoke(dir);
                }

                float distance = MKMath.GetLinearDistanceFrom(position, nearEnemyPos);
                if (distance >= previousDistance)
                {
                    brain.fitnessReward += 20;
                    brain.fitnessMultiplier += 0.10f;
                }
                else
                {
                    brain.fitnessMultiplier -= 0.05f;
                }
                previousDistance = distance;
            });
            return behaviour;
        }

        public override BehavioursActions GetOnExitBehaviour(params object[] parameters)
        {
            Simulation sim = parameters.Length > 1 ? parameters[1] as Simulation : null;
            sim?.SetBrainActive(brain, false);
            return default;
        }
    }

    public class HerbDead : State
    {
        public override BehavioursActions GetOnEnterBehaviour(params object[] parameters)
        {
            BehavioursActions behaviour = new BehavioursActions();
            UnityEngine.Debug.Log("Herbivore has died.");
            return behaviour;
        }
        public override BehavioursActions GetTickBehaviour(params object[] parameters)
        {
            BehavioursActions behaviour = new BehavioursActions();
            return behaviour;
        }

        public override BehavioursActions GetOnExitBehaviour(params object[] parameters)
        {
            BehavioursActions behaviour = new BehavioursActions();
            return behaviour;
        }

    }
}
