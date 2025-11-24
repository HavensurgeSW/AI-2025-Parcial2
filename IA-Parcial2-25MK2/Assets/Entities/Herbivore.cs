using IA_Library_MK2.FSM;
using IA_Library_MK2.Grid;
using IA_Library_MK2.NN;
using MKUtil;
using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Windows;
using static UnityEngine.InputSystem.OnScreen.OnScreenStick;

namespace IA_Library_MK2.Entities
{
    public class Herbivore : AI_Agent
    {
        public NeuralNetwork moveFoodBrain;
        public NeuralNetwork eatBrain;
        public NeuralNetwork moveToEscapeBrain;

        public Genome moveFoodGenome;
        public Genome eatGenome;
        public Genome moveToEscapeGenome;


        private MKUtil.Vector2 nearestFoodPosition;
        private MKUtil.Vector2 nearestEnemyPosition;
        private Plant nearestFood;

        public int lives = 3;
        public bool hasEaten = false;

        float[] moveInputs;

        public Herbivore() : base()
        {

        }

        public Herbivore(Simulation sm, MKGrid grid, NeuralNetwork StateBrain, NeuralNetwork moveToFoodBrain, NeuralNetwork moveToEscapeBrain, NeuralNetwork eatBrain) : base(sm, grid, StateBrain)
        {
            SM = sm;
            this.grid = grid;
            nearestFoodPosition = new MKUtil.Vector2(0, 0);

            this.moveFoodBrain = moveToFoodBrain;
            this.moveToEscapeBrain = moveToEscapeBrain;
            this.eatBrain = eatBrain;


            maxFood = 2;
            Action<MKUtil.Vector2> onMove = MoveTo;
            Action chomp = onAte;


            fsm.AddBehaviour<HerbMoveToFood>(
                States.MoveToFood,
                onEnterParameters: () => new object[] { moveFoodBrain, SM },
                onTickParameters: () => new object[]
                {
                    moveFoodBrain.outputs, position, nearestFoodPosition, onMove, nearestFood, grid.gridSize, chomp
                },
                onExitParameters: () => new object[] { moveFoodBrain, SM }
            );

            fsm.AddBehaviour<HerbEating>(
                States.Eating,
                onEnterParameters: () => new object[] { eatBrain, SM },
                onTickParameters: () => new object[]
                {
                    this.eatBrain.outputs,
                    position,
                    nearestFoodPosition,
                    hasEaten,            // bool hasEatenEnoughFood substitute (adapt if different)
                    0,                   // eatingCounter (replace with real counter variable)
                    nearestFood,
                    (Action<bool>)(v => hasEaten = v),
                    (Action<int>)(_ => { }),
                    maxFood
                },
                onExitParameters: () => new object[] { eatBrain, SM }
            );

            fsm.AddBehaviour<HerbEscape>(
                States.MoveEscape,
                onEnterParameters: () => new object[] { moveToEscapeBrain, SM },
                onTickParameters: () => new object[]
                {
                    moveToEscapeBrain.outputs, position, nearestEnemyPosition, onMove
                },
                onExitParameters: () => new object[] { moveToEscapeBrain, SM }
            );

            fsm.SetTransition(States.MoveToFood, Flags.OnTransitionEat, States.Eating);
            fsm.SetTransition(States.MoveToFood, Flags.OnTransitionMoveEscape, States.MoveEscape);

            fsm.SetTransition(States.Eating, Flags.OnTransitionMoveEscape, States.MoveEscape);
            fsm.SetTransition(States.Eating, Flags.OnTransitionMoveToEat, States.MoveToFood);

            fsm.SetTransition(States.MoveEscape, Flags.OnTransitionMoveToEat, States.MoveToFood);
            fsm.SetTransition(States.MoveEscape, Flags.OnTransitionEat, States.Eating);

            fsm.ForcedState(States.MoveToFood);
        }
        public override void Update(float deltaTime)
        {
            fsm.Tick();
        }

        public override void ApplyFitness()
        {
            moveFoodBrain.ApplyFitness();
            eatBrain.ApplyFitness();
            moveToEscapeBrain.ApplyFitness();

            stateBrain.fitnessMultiplier = 1.0f;
            stateBrain.fitnessReward = 0f;
            stateBrain.fitnessReward += eatBrain.fitnessReward + moveFoodBrain.fitnessReward + moveToEscapeBrain.fitnessReward; 
            //stateBrain.fitnessReward += moveFoodBrain.fitnessReward;

            stateBrain.fitnessMultiplier += eatBrain.fitnessMultiplier + moveFoodBrain.fitnessMultiplier + moveToEscapeBrain.fitnessMultiplier;
            //stateBrain.fitnessMultiplier += moveFoodBrain.fitnessMultiplier;
            stateBrain.ApplyFitness();
        }

        void onAte()
        {
            hasEaten = true;
        }   

        public override void SetBrain(Genome genome, NeuralNetwork brain)
        {
            this.moveFoodGenome = genome;
            this.moveFoodBrain = brain;
            moveInputs = new float[brain.inputsCount];
            //OnReset();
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
            lives = 3;
            hasEaten = false;
            eaten = false;
            currentFood = 0;

            position.y = 0;

            moveFoodBrain.ResetFitness();
            stateBrain.ResetFitness();
            eatBrain.ResetFitness();

            fsm.ForcedState(States.MoveToFood);
        }

        public override void SetEatState(bool state)
        {
            hasEaten = state;
        }

        public void ReceiveDamage()
        {
            lives--;
            if (lives <= 0)
            {
                fsm.ForcedState(States.Dead);
            }
        }

        public override void SettingBrainUpdate(float deltaTime)
        {
            MoveBrainUpdate();
            EatBrainUpdate();
            EscapeBrainUpdate();
        }

        void MoveBrainUpdate() {

            float[] moveInputs = new float[moveFoodBrain.inputsCount];
            for (int i = 0; i < moveInputs.Length; i++) moveInputs[i] = 0f;

            nearestFoodPosition = grid.NearestPlantByGrid(position);
            nearestFood = grid.GetPlantAtCoord(nearestFoodPosition);

            moveInputs[0] = position.x;
            moveInputs[1] = position.y;

            moveInputs[2] = nearestFoodPosition.x;
            moveInputs[3] = nearestFoodPosition.y;

            moveFoodBrain.inputs = moveInputs;
        }

        void EatBrainUpdate()
        {
            float[] eatInputs = new float[eatBrain.inputsCount];
            for (int i = 0; i < eatInputs.Length; i++) eatInputs[i] = 0f;
            nearestFoodPosition = grid.NearestPlantByGrid(position);
            nearestFood = grid.GetPlantAtCoord(nearestFoodPosition);
            eatInputs[0] = position.x;
            eatInputs[1] = position.y;
            eatInputs[2] = nearestFoodPosition.x;
            eatInputs[3] = nearestFoodPosition.y;
            eatBrain.inputs = eatInputs;
        }   

        void EscapeBrainUpdate()
        {
            //ESCAPE
            float[] escapeInputs = new float[moveToEscapeBrain.inputsCount];
            for (int i = 0; i < escapeInputs.Length; i++) escapeInputs[i] = 0f;

            nearestEnemyPosition = SM.GetNearestCarnivorePosition(position);

            escapeInputs[0] = position.x;
            escapeInputs[1] = position.y;
            escapeInputs[2] = nearestEnemyPosition.x;
            escapeInputs[3] = nearestEnemyPosition.y;

            moveToEscapeBrain.inputs = escapeInputs;
        }
    }
}