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

        float previousDistance; //Interno, no necesito pasarlo como parámetro

        public override BehavioursActions GetOnEnterBehaviour(params object[] parameters)
        {
            brain = parameters[0] as NeuralNetwork;
            positiveHalf = 0.5f;
            negativeHalf = -0.5f;

            previousDistance = float.PositiveInfinity;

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
            bool hasCrossedRubicon = (bool)parameters[6];
            Action onRubicon = parameters[7] as Action;

            BehavioursActions behaviour = new BehavioursActions();

            behaviour.AddMainThreadBehaviour(0, () =>
            {
                int movementPerTurn = 0;

                if (outputs[0] > positiveHalf)
                {
                    movementPerTurn = 3;
                }
                else if (outputs[0] < positiveHalf && outputs[0] > 0)
                {
                    movementPerTurn = 2;
                }
                else if (outputs[0] < 0 && outputs[0] > negativeHalf)
                {
                    movementPerTurn = 1;
                }
                else if (outputs[0] < negativeHalf)
                {
                    movementPerTurn = 0;
                }
                UnityEngine.Debug.Log("Moves this turn:" + movementPerTurn);

                float aux = -1;
                int auxResult = 0;
                for (int i = 1; i < outputs.Length-1; i++)
                {
                    if (outputs[i] > aux) { 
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
                        // hit boundary; stop movement this turn
                        break;
                    }

                    // Reward/punish based on closeness to the grid center (24,24)
                    MKUtil.Vector2 center = new MKUtil.Vector2(24, 24);
                    float distanceFromCenter = MKMath.GetLinearDistanceFrom(newPos, center);

                    if (distanceFromCenter <= previousDistance)
                    {
                        brain.fitnessReward += 2f;
                        brain.fitnessMultiplier = 1.00f;
                    }
                    else
                    {
                        brain.fitnessReward -= 2f;
                        // keep multiplier from going negative
                        brain.fitnessMultiplier = Math.Max(0.1f, brain.fitnessMultiplier - 0.10f);
                    }

                    previousDistance = distanceFromCenter;

                    //if (newPos.x == nearFoodPos.x && newPos.y == nearFoodPos.y) { 
                    //    UnityEngine.Debug.Log("Reached food!");
                    //}
                }
                
            });
            return behaviour;
        }

        public override BehavioursActions GetOnExitBehaviour(params object[] parameters)
        {
            BehavioursActions behaviour = new BehavioursActions();
            return behaviour;
        }
    }
}
