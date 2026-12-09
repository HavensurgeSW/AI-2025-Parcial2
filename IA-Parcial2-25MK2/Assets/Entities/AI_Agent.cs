using MKFinal.FSM.Core;
using IA_Library_MK2.NN;
using IA_Library_MK2.Grid;
using MKUtil;
using IA_Library_MK2;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

namespace MKFinal.Entities
{
    public abstract class AI_Agent
    {
        public enum States
        {
            MoveToFood,
            MoveEscape,
            Eating,
            Dead,
            Carcass
        }

        public enum Flags
        {
            OnTransitionMoveToEat,
            OnTransitionMoveEscape,
            OnTransitionEat,
            OnTransitionDeath,
            OnTransitionCorpse,
        }

        public NeuralNetwork stateBrain;
        public BrainModel BF;

        protected FSM<States, Flags> fsm;

        public Simulation SM;

        public MKGrid grid;
        public Vector2 position;


        public bool eaten = false;
        public int maxFood;
        public int currentFood;
        public bool canRepoduce = false;

        public AI_Agent()
        {
        }
        public AI_Agent(Simulation sm, MKGrid g, NeuralNetwork main)
        {   
            grid = g;
            SM = sm;
            stateBrain = main;

            fsm = new FSM<States, Flags>(States.Idle);
            fsm.ForceSetState(States.MoveToFood);
        }

        public abstract void SetBrain(Genome genome, NeuralNetwork brain);

        public abstract void Reset();
        public abstract void Update(float deltaTime);
        public abstract void ChooseNextState(float[] outputs);
        public abstract void MoveTo(Vector2 direction);
        public abstract Vector2 GetNearestFoodPosition();
        public abstract void SetEatState(bool state);
        public abstract void ApplyFitness();
        public abstract void SettingBrainUpdate(float deltaTime);
        public abstract void AskForTransition();
    }
}
