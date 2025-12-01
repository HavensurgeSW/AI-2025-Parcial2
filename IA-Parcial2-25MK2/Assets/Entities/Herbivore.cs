using IA_Library_MK2.FSM;
using IA_Library_MK2.Grid;
using IA_Library_MK2.NN;
using MKUtil;
using System;
using System.Collections.Generic;
using System.Text;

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

        // Die after 2 hits per spec
        public int lives = 2;
        public bool hasEaten = false;
        public bool canBeEatenByCarn = false; 
        public bool canBeEatenByScav = false;

        public string debugInfo = "";

        public bool movedAfterEatingRewarded = false;

        public int eatingCounter = 0;
        public Plant currentPlantBeingEaten = null;

        // ensure damage accounting is atomic and counted once
        private readonly object damageLock = new object();
        private bool killCredited = false;

        public Herbivore() : base()
        {

        }

        public Herbivore(Simulation sm, MKGrid grid, NeuralNetwork StateBrain, NeuralNetwork moveToFoodBrain, NeuralNetwork moveToEscapeBrain, NeuralNetwork eatBrain) : base(sm, grid, StateBrain)
        {
            SM = sm;
            this.grid = grid;
            nearestFoodPosition = new MKUtil.Vector2(0, 0);

            this.stateBrain = StateBrain;
            SM.SetBrainActive(this.stateBrain, true);
            this.moveFoodBrain = moveToFoodBrain;
            this.moveToEscapeBrain = moveToEscapeBrain;
            this.eatBrain = eatBrain;
            maxFood = 5;

            Action<MKUtil.Vector2> onMove = MoveTo;
            Action onTransitionCriteriaMet = AskForTransition;

            fsm.AddBehaviour<HerbMoveToFood>(
                States.MoveToFood,
                onEnterParameters: () => new object[] { moveFoodBrain, SM },
                onTickParameters: () => new object[] 
                {
                    moveFoodBrain.outputs, position, nearestFoodPosition, onMove, onTransitionCriteriaMet, nearestFood, grid.gridSize, this
                },
                onExitParameters: () => new object[] { moveFoodBrain, SM }
            );

            fsm.AddBehaviour<HerbEating>(
                States.Eating,
                onEnterParameters: () => new object[] { eatBrain, SM },
                // pass the Herbivore instance so the state can persist the eatingCounter and currentPlantBeingEaten
                onTickParameters: () => new object[]
                {
                    this.eatBrain.outputs,
                    position,
                    nearestFoodPosition,
                    nearestFood,
                    onTransitionCriteriaMet,
                    this,
                    maxFood
                },
                onExitParameters: () => new object[] { eatBrain, SM }
            );

            fsm.AddBehaviour<HerbEscape>(
                States.MoveEscape,
                onEnterParameters: () => new object[] { moveToEscapeBrain, SM },
                onTickParameters: () => new object[] 
                {
                    moveToEscapeBrain.outputs, position, nearestEnemyPosition, onMove, onTransitionCriteriaMet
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

            stateBrain.fitnessMultiplier += eatBrain.fitnessMultiplier + moveFoodBrain.fitnessMultiplier + moveToEscapeBrain.fitnessMultiplier;
            stateBrain.ApplyFitness();
        }
        public override void SetBrain(Genome genome, NeuralNetwork brain)
        {
            if (brain == moveFoodBrain)
            {
                moveFoodGenome = genome;
                if (!ReferenceEquals(moveFoodBrain, brain))
                    moveFoodBrain = brain;
            }
            else if (brain == eatBrain)
            {
                eatGenome = genome;
                if (!ReferenceEquals(eatBrain, brain))
                    eatBrain = brain;
            }
            else if (brain == moveToEscapeBrain)
            {
                moveToEscapeGenome = genome;
                if (!ReferenceEquals(moveToEscapeBrain, brain))
                    moveToEscapeBrain = brain;
            }
        }

        public override void ChooseNextState(float[] outputs)
        {
            if (outputs[0] > 0.0f)
                fsm.Transition(Flags.OnTransitionMoveToEat);
            else if (outputs[1] > 0.0f)
                fsm.Transition(Flags.OnTransitionMoveEscape);
            else if (outputs[2] > 0.0f)
                fsm.Transition(Flags.OnTransitionEat);
        }
        
        public override void AskForTransition()
        {
            if (stateBrain == null || stateBrain.outputs == null) return;
            float[] outputs = stateBrain.outputs;
            if (outputs.Length >= 3)
            {
                if (outputs[2] > 0.0f)
                {
                    fsm.Transition(Flags.OnTransitionEat);
                }
                else if (outputs[1] > 0.0f)
                {
                    fsm.Transition(Flags.OnTransitionMoveEscape);
                }
                else if (outputs[0] > 0.0f)
                {
                    fsm.Transition(Flags.OnTransitionMoveToEat);
                }
            }
            else
            {                
                if (outputs.Length > 0 && outputs[0] > 0.0f)
                {
                    fsm.Transition(Flags.OnTransitionMoveToEat);
                }
            }
        }

        public override void MoveTo(MKUtil.Vector2 direction)
        {
            // Freeze movement for first N generations as configured in Simulation
            if (SM != null && SM.IsHerbivoreMovementFrozen)
            {
                return;
            }

            int newX = position.x + direction.x;
            int newY = position.y + direction.y;
            newX = MKUtil.MKMath.Clamp(newX, 0, Math.Max(0, (int)grid.gridSize.x - 1));
            newY = MKUtil.MKMath.Clamp(newY, 0, Math.Max(0, (int)grid.gridSize.y - 1));

            position = new MKUtil.Vector2(newX, newY);
        }

        public override void Reset()
        {
            lives = 2;
            hasEaten = false;
            eaten = false;
            currentFood = 0;

            eatingCounter = 0;
            currentPlantBeingEaten = null;  

            moveFoodBrain?.ResetFitness();
            moveToEscapeBrain?.ResetFitness();
            stateBrain?.ResetFitness();
            eatBrain?.ResetFitness();

            canBeEatenByCarn = false;
            canBeEatenByScav = false;
            killCredited = false; // reset

            movedAfterEatingRewarded = false;
            canRepoduce = false;

            fsm.ForcedState(States.MoveToFood);
        }

        public override void SetEatState(bool state)
        {
            hasEaten = state;
        }

        // ensure lethal blow sets carcass flags and resets kill credit
        public bool ReceiveDamage()
        {
            lock (damageLock)
            {
                if (lives <= 0) return false;

                lives--;
                if (lives <= 0)
                {
                    canBeEatenByCarn = true;
                    canBeEatenByScav = true;
                    killCredited = false; // allow one credit
                    fsm.ForcedState(States.Dead);
                    return true;
                }
                return false;
            }
        }

        // allow one-time kill credit from carnivore side
        public bool TryCreditKill()
        {
            lock (damageLock)
            {
                if (lives > 0) return false;        // not dead, no credit
                if (killCredited) return false;     // already credited
                killCredited = true;
                return true;
            }
        }

        public bool CanBeEaten()
        {
            return canBeEatenByCarn;
        }

        public override void SettingBrainUpdate(float deltaTime)
        {
            nearestEnemyPosition = SM.GetNearestCarnivorePosition(position);
            nearestFoodPosition = SM.GetNearestPlantPosition(position);
            nearestFood = grid.GetPlantAtCoord(nearestFoodPosition);

            StateBrainUpdate();
            MoveBrainUpdate();
            EatBrainUpdate();
            EscapeBrainUpdate();
        }
        void StateBrainUpdate() {   

            stateBrain.inputs = new float[] { 
                position.x, position.y, nearestFoodPosition.x, nearestFoodPosition.y,
                hasEaten ? 1: -1,
                nearestEnemyPosition.x, nearestEnemyPosition.y
            };
        }
        void MoveBrainUpdate()
        {

            float[] moveInputs = new float[moveFoodBrain.inputsCount];
            for (int i = 0; i < moveInputs.Length; i++) moveInputs[i] = 0f;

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
            eatInputs[0] = position.x;
            eatInputs[1] = position.y;
            eatInputs[2] = nearestFoodPosition.x;
            eatInputs[3] = nearestFoodPosition.y;
            eatBrain.inputs = eatInputs;
        }

        void EscapeBrainUpdate()
        {
            float[] escapeInputs = new float[moveToEscapeBrain.inputsCount];
            for (int i = 0; i < escapeInputs.Length; i++) escapeInputs[i] = 0f;

            escapeInputs[0] = position.x;
            escapeInputs[1] = position.y;
            escapeInputs[2] = nearestEnemyPosition.x;
            escapeInputs[3] = nearestEnemyPosition.y;

            moveToEscapeBrain.inputs = escapeInputs;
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
    }
}