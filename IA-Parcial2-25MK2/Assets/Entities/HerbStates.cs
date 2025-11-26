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
            Action askForTransition = parameters[4] as Action;
            Plant plant = parameters[5] as Plant;
            Vector2 mapSize = (Vector2)parameters[6];
            Herbivore herb = parameters.Length > 7 ? parameters[7] as Herbivore : null;

            BehavioursActions behaviour = new BehavioursActions();
            behaviour.AddMultitreadableBehaviours(0, () =>
            {
                int movementPerTurn = 0;
                if (outputs[0] > positiveHalf) movementPerTurn = 3;
                else if (outputs[0] > 0) movementPerTurn = 2;
                else if (outputs[0] > negativeHalf) movementPerTurn = 1;
                else movementPerTurn = 0;

                // reward the moveFood brain once when the herb starts moving after having eaten
                if (herb != null && herb.hasEaten && movementPerTurn > 0 && !herb.movedAfterEatingRewarded)
                {
                    brain.fitnessReward += 15f;
                    brain.fitnessMultiplier += 0.05f;
                    herb.movedAfterEatingRewarded = true;
                }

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

                // central vertical band (25%..75%) to lightly encourage staying in this band
                int bandMinY = (int)(mapSize.y / 4f);
                int bandMaxY = (int)((mapSize.y * 3f) / 4f);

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

                    // small encouragement for being inside the central vertical band
                    if (newPos.y >= bandMinY && newPos.y <= bandMaxY)
                    {
                        brain.fitnessReward += 0.2f;
                    }
                    // small penalty for moving into the upper quarter (75%-100%)
                    else if (newPos.y > bandMaxY)
                    {
                        brain.fitnessReward -= 0.5f;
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
                        // reward arrival to the plant cell — strong immediate incentive
                        brain.fitnessReward += 50f;
                        brain.fitnessMultiplier += 0.20f;
                                               
                        askForTransition?.Invoke();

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
            UnityEngine.Debug.Log("Herbivore started eating.");
            return default;
        }

        public override BehavioursActions GetTickBehaviour(params object[] parameters)
        {
            // parameters: outputs, position, nearFoodPos, plant, askForTransition, herbivore, maxEating
            float[] outputs = parameters[0] as float[];
            Vector2 position = (Vector2)parameters[1];
            Vector2 nearFoodPos = (Vector2)parameters[2];
            Plant plant = parameters[3] as Plant;
            Action askForTransition = parameters.Length > 4 ? parameters[4] as Action : null;
            Herbivore herb = parameters.Length > 5 ? parameters[5] as Herbivore : null;
            int maxEating = parameters.Length > 6 ? (int)parameters[6] : 0;

            BehavioursActions behaviour = new BehavioursActions();
            behaviour.AddMultitreadableBehaviours(0, () =>
            {
                // If there is no plant at the location, do nothing
                if (plant == null || plant.isDepleted) return;

                // If herb switched to a different plant, reset counter
                if (herb.currentPlantBeingEaten == null || herb.currentPlantBeingEaten != plant)
                {
                    herb.currentPlantBeingEaten = plant;
                    herb.eatingCounter = 0;
                }

                if (outputs[0] >= 0f)
                {
                    // Herbivore attempts to eat this turn
                    if (position.x == nearFoodPos.x && position.y == nearFoodPos.y && !herb.hasEaten && !plant.isDepleted)
                    {
                        plant.Eat(1);
                        herb.eatingCounter++;
                        brain.fitnessReward += 20;

                        if (herb.eatingCounter >= maxEating)
                        {
                            herb.hasEaten = true;
                            // reset movedAfterEatingRewarded so the next move after eating can be rewarded
                            herb.movedAfterEatingRewarded = false;
                            brain.fitnessReward += 30;

                            // finished eating -> let the agent ask for a transition
                            askForTransition?.Invoke();
                            herb.eatingCounter = 0;
                        }
                    }
                    else if (herb.hasEaten || (position.x != nearFoodPos.x && position.y == nearFoodPos.y))
                    {
                        brain.fitnessMultiplier -= 0.05f;
                    }
                }
                else
                {
                    if (position.x != nearFoodPos.x && position.y == nearFoodPos.y && !herb.hasEaten)
                    {
                        brain.fitnessMultiplier -= 0.05f;
                    }
                    else if (herb.hasEaten)
                    {
                        brain.fitnessMultiplier += 0.10f;
                        // optionally ask for transition if already eaten
                        askForTransition?.Invoke();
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
            Action askForTransition = parameters.Length > 4 ? parameters[4] as Action : null;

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

                    // if moving away successfully, ask agent if it wants to transition back to another state
                    askForTransition?.Invoke();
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
