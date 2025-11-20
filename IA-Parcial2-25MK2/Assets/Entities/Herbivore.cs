using IA_Library_MK2.FSM;
using IA_Library_MK2.Grid;
using IA_Library_MK2.NN;
using MKUtil;
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace IA_Library_MK2.Entities
{
    public class Herbivore : AI_Agent
    {
        public NeuralNetwork moveFoodBrain;

        private MKUtil.Vector2 nearestFoodPosition;
        private Plant nearestFood;

        int maxMovesPerTurn = 3;
        public int lives = 3;
        public bool hasEaten = false;

        public Herbivore() : base()
        {

        }

        public Herbivore(Simulation sm, MKGrid grid, NeuralNetwork StateBrain, NeuralNetwork moveToFoodBrain) : base(sm, grid, StateBrain)
        {
            SM = sm;
            this.grid = grid;
            nearestFoodPosition = new MKUtil.Vector2(0, 0);

            maxFood = 2;
            moveFoodBrain = moveToFoodBrain;
            Action<MKUtil.Vector2> onMove;

            onMove = MoveTo;

            fsm.AddBehaviour<HerbMoveToFood>(States.MoveToFood,
                onEnterParameters: () => { return new object[] { moveToFoodBrain }; },
                onTickParameters: () =>
                {
                    return new object[]
                    {
                        moveToFoodBrain.outputs, position, nearestFoodPosition, onMove, nearestFood, grid.gridSize
                    };
                });
            fsm.SetTransition(States.MoveToFood, Flags.OnTransitionEat, States.Eating);

            fsm.ForcedState(States.MoveToFood);
        }
        public override void Update(float deltaTime)
        {
            fsm.Tick();
        }

        public override void ApplyFitness()
        {
            moveFoodBrain.ApplyFitness();

            stateBrain.fitnessMultiplier = 1.0f;
            stateBrain.fitnessReward = 0f;
            //stateBrain.fitnessReward += eatBrain.FitnessReward + moveFoodBrain.fitnessReward + moveToEscapeBrain.FitnessReward; PENDING añadir los otros cerebros
            Debug.Log("MoveFood Brain Fitness Reward: " + moveFoodBrain.fitnessReward);
            stateBrain.fitnessReward += moveFoodBrain.fitnessReward;

            //stateBrain.fitnessMultiplier += eatBrain.FitnessMultiplier + moveToFoodBrain.FitnessMultiplier + moveToEscapeBrain.FitnessMultiplier;
            stateBrain.fitnessMultiplier += moveFoodBrain.fitnessMultiplier;
            stateBrain.ApplyFitness();
        }

        public override void ChooseNextState(float[] outputs)
        {
            throw new NotImplementedException();
        }

        public override MKUtil.Vector2 GetNearestFoodPosition()
        {
            return SM.GetNearestPlantPosition(position);
        }

        public void SetNearestPlant(Plant plant)
        {
            nearestFood = plant;
        }   

        public void SetNearestPlantPosition(MKUtil.Vector2 pos)
        {
            nearestFoodPosition = pos;
        }

        public override void MoveTo(MKUtil.Vector2 direction)
        {

            int newX = position.x + direction.x;
            int newY = position.y + direction.y;
            newX = MKUtil.MKMath.Clamp(newX, 0, Math.Max(0, (int)grid.gridSize.x - 1));
            newY = MKUtil.MKMath.Clamp(newY, 0, Math.Max(0, (int)grid.gridSize.y - 1));

            position = new MKUtil.Vector2(newX, newY);
        }

        public override void Reset()
        {
            // Reset basic agent state for a new generation
            lives = 3;
            hasEaten = false;
            eaten = false;
            currentFood = 0;

            // Place back on the bottom row (y = 0). Keep X as-is to preserve distribution,
            // or set X explicitly here if you prefer a particular spawn arrangement.
            position.y = 0;

            moveFoodBrain.ResetFitness();
            stateBrain.ResetFitness();

            fsm.ForcedState(States.MoveToFood);
        }

        public override void SetEatState(bool state)
        {
            hasEaten = state;
        }

        public override void SettingBrainUpdate(float deltaTime)
        {
            float[] inputs = new float[moveFoodBrain.inputsCount];
            for (int i = 0; i < inputs.Length; i++) inputs[i] = 0f;

            // Normalize positions to [0,1] relative to grid size so activations don't explode
            float gridW = Math.Max(1, (float)grid.gridSize.x * grid.cellSize);
            float gridH = Math.Max(1, (float)grid.gridSize.y * grid.cellSize);

            inputs[0] = position.x / gridW;
            inputs[1] = position.y / gridH;

            // GUIDANCE CHANGE: use grid center (world-space) instead of nearest plant
            float centerWorldX = gridW / 2f;
            float centerWorldY = gridH / 2f;

            // store a nearestFoodPosition value so FSM behaviours that rely on it get the center point
            nearestFoodPosition = new MKUtil.Vector2((int)centerWorldX, (int)centerWorldY);

            // normalized center inputs (should be ~0.5)
            inputs[2] = 24;
            inputs[3] = 24;

            Debug.Log("Inputs 2 and 3: " + inputs[2]+" " + inputs[3]);

            moveFoodBrain.inputs = inputs;
        }

    }
}
