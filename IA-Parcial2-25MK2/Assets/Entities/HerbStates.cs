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
            positiveHalf = MKMath.Sigmoid(0.5f, brain.p);
            negativeHalf = MKMath.Sigmoid(-0.5f, brain.p);

            moveUtil.positiveHalf = positiveHalf;
            moveUtil.negativeHalf = negativeHalf;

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
            behaviour.AddMultitreadableBehaviours(0, () =>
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

                Vector2 dir = moveUtil.GetDir(outputs[1]);               

                int minX = 0;
                int minY = 0;
                int maxX = Math.Max(0, mapSize.x - 1);
                int maxY = Math.Max(0, mapSize.y - 1);

                for (int i = 0; i < movementPerTurn; i++)
                {  
                    Vector2 newPos = new Vector2(position.x + dir.x, position.y + dir.y);

                    newPos.x = MKMath.Clamp(newPos.x, minX, maxX);
                    newPos.y = MKMath.Clamp(newPos.y, minY, maxY);

                    onMove?.Invoke(newPos);

                    if ((newPos.x == minX && dir.x < 0) || (newPos.x == maxX && dir.x > 0) ||
                        (newPos.y == minY && dir.y < 0) || (newPos.y == maxY && dir.y > 0))
                    {
                        break;
                    }

                    //FITNESS LOGIC
                    float distanceFromFood = MKMath.GetLinearDistanceFrom(newPos, nearFoodPos);
                    if (distanceFromFood <= previousDistance)
                    {
                        brain.fitnessReward += 2;
                        brain.fitnessMultiplier = 1.00f;
                    }
                    else
                    {
                        brain.fitnessMultiplier -= 0.10f;
                    }

                    //if (dir.y > 0) { 
                    //    brain.fitnessReward += 2;
                    //    brain.fitnessMultiplier = 1.0f;
                    //}
                    //if(position.y>12 && !hasCrossedRubicon)
                    //{
                    //    onRubicon?.Invoke();
                    //}


                    previousDistance = distanceFromFood;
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
