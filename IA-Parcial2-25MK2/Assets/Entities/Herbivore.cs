using MKFinal.FSM.Core;
using MKFinal.Entities;
using IA_Library_MK2.Grid;
using IA_Library_MK2.NN;
using MKUtil;
using System;
using System.Collections.Generic;
using System.Text;
using MKFinal.Navigation.Graph;
using MKFinal.World;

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
        private ResourceNode nearestWoodResource;

        public ResourceNode currentResourceBeingHarvested = null;

        public int lives = 1;
        public bool hasEaten = false;
        public bool canBeEatenByCarn = false; 
        public bool canBeEatenByScav = false;

        public string debugInfo = "";

        public bool movedAfterEatingRewarded = false;

        private readonly object damageLock = new object();

        public Herbivore() : base()
        {

        }

        public Herbivore(
            Simulation sm,
            Graph<MapNode> graph,
            NeuralNetwork StateBrain,
            NeuralNetwork moveToFoodBrain,
            NeuralNetwork moveToEscapeBrain,
            NeuralNetwork eatBrain) : base(sm, graph, StateBrain)
        {
            nearestFoodPosition = new MKUtil.Vector2(-1, -1);
            nearestWoodResource = null;

            this.stateBrain = StateBrain;
            SM.SetBrainActive(stateBrain, true);
            this.moveFoodBrain = moveToFoodBrain;
            this.moveToEscapeBrain = moveToEscapeBrain;
            this.eatBrain = eatBrain;
            maxFood = 5;

            Action<MKUtil.Vector2> onMove = MoveTo;
            Action onTransitionCriteriaMet = AskForTransition;

            fsm.AddState<HerbMoveToFood>(
                States.MoveToFood,
                onEnterParameters: () => new object[] { moveFoodBrain, SM },
                onTickParameters: () => new object[]
                {
                    moveFoodBrain.outputs,
                    position,
                    nearestFoodPosition,
                    onMove,
                    onTransitionCriteriaMet,
                    nearestWoodResource,
                    GraphDimensions,
                    this
                },
                onExitParameters: () => new object[] { moveFoodBrain, SM }
            );

            fsm.AddState<HerbEating>(
                States.Eating,
                onEnterParameters: () => new object[] { eatBrain, SM },
                onTickParameters: () => new object[]
                {
                    eatBrain.outputs,
                    position,
                    nearestFoodPosition,
                    nearestWoodResource,
                    onTransitionCriteriaMet,
                    this
                },
                onExitParameters: () => new object[] { eatBrain, SM }
            );

            fsm.AddState<HerbEscape>(
                States.MoveEscape,
                onEnterParameters: () => new object[] { moveToEscapeBrain, SM },
                onTickParameters: () => new object[]
                {
                    moveToEscapeBrain.outputs,
                    position,
                    nearestEnemyPosition,
                    onMove,
                    onTransitionCriteriaMet,
                    GraphDimensions
                },
                onExitParameters: () => new object[] { moveToEscapeBrain, SM }
            );

            fsm.SetTransition(States.MoveToFood, Flags.OnTransitionEat, States.Eating);
            fsm.SetTransition(States.MoveToFood, Flags.OnTransitionMoveEscape, States.MoveEscape);
            fsm.SetTransition(States.Eating, Flags.OnTransitionMoveEscape, States.MoveEscape);
            fsm.SetTransition(States.Eating, Flags.OnTransitionMoveToEat, States.MoveToFood);
            fsm.SetTransition(States.MoveEscape, Flags.OnTransitionMoveToEat, States.MoveToFood);
            fsm.SetTransition(States.MoveEscape, Flags.OnTransitionEat, States.Eating);

            fsm.ForceSetState(States.MoveToFood);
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
            if (SM != null && SM.IsHerbivoreMovementFrozen)
                return;

            MKUtil.Vector2 dimensions = GraphDimensions;
            int newX = MKUtil.MKMath.Clamp(position.x + direction.x, 0, Math.Max(0, dimensions.x - 1));
            int newY = MKUtil.MKMath.Clamp(position.y + direction.y, 0, Math.Max(0, dimensions.y - 1));

            MapNode destination = graph.GetNodeAt(
                new System.Numerics.Vector2(newX, newY));

            if (destination == null || destination.IsBlocked())
                return;

            position = new MKUtil.Vector2(newX, newY);
        }

        public override void Reset()
        {
            lives = 1;
            hasEaten = false;
            eaten = false;
            currentFood = 0;
            currentResourceBeingHarvested = null;
            ClearFoodTarget();

            moveFoodBrain?.ResetFitness();
            moveToEscapeBrain?.ResetFitness();
            stateBrain?.ResetFitness();
            eatBrain?.ResetFitness();

            canBeEatenByCarn = false;
            canBeEatenByScav = false;
            movedAfterEatingRewarded = false;
            canRepoduce = false;

            fsm.ForceSetState(States.MoveToFood);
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
                    fsm.ForceSetState(States.Dead);
                    return true;
                }
                return false;
            }
        }

        public bool CanBeEaten()
        {
            return canBeEatenByCarn;
        }

        public override void SettingBrainUpdate(float deltaTime)
        {
            nearestEnemyPosition = SM.GetNearestCarnivorePosition(position);

            if (nearestWoodResource == null)
            {
                nearestFoodPosition = SM.GetNearestWoodResourcePosition(position);
                nearestWoodResource = SM.GetWoodResourceAtPosition(nearestFoodPosition);
            }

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
            Vector2 dimensions = GraphDimensions;
            float maxX = Math.Max(1f, dimensions.x - 1f);
            float maxY = Math.Max(1f, dimensions.y - 1f);

            moveInputs[0] = position.x / maxX;
            moveInputs[1] = position.y / maxY;
            moveInputs[2] = (nearestFoodPosition.x - position.x) / maxX;
            moveInputs[3] = (nearestFoodPosition.y - position.y) / maxY;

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
            return nearestFoodPosition;
        }

        public void SetNearestPlantPosition(MKUtil.Vector2 pos)
        {
            nearestFoodPosition = pos;
        }

        public void ReturnToResourceSearch()
        {
            currentResourceBeingHarvested = null;
            fsm.Transition(Flags.OnTransitionMoveToEat);
        }

        private void ClearFoodTarget()
        {
            nearestWoodResource = null;
            nearestFoodPosition = new MKUtil.Vector2(-1, -1);
        }
    }
}