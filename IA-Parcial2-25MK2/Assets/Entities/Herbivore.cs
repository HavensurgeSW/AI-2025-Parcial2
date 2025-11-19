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
            throw new NotImplementedException();
        }

        public override void ChooseNextState(float[] outputs)
        {
            throw new NotImplementedException();
        }

        public override MKUtil.Vector2 GetNearestFoodPosition()
        {
            return SM.GetNearestPlantPosition(position);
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
            throw new NotImplementedException();
        }

        public override void SetEatState(bool state)
        {
            throw new NotImplementedException();
        }

        public override void SettingBrainUpdate(float deltaTime)
        {
            float[] inputs = new float[moveFoodBrain.inputsCount];
            for (int i = 0; i < inputs.Length; i++) inputs[i] = 0f;

            inputs[0] = position.x;
            inputs[1] = position.y;
            nearestFoodPosition = SM.GetNearestPlantPosition(position);
            inputs[2] = nearestFoodPosition.x;
            inputs[3] = nearestFoodPosition.y;
            moveFoodBrain.inputs = inputs;
        }

    }
}
