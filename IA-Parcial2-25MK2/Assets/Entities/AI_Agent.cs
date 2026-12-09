using MKFinal.FSM.Core;
using MKFinal.Navigation.Graph;
using IA_Library_MK2.NN;
using MKUtil;
using IA_Library_MK2;
using System;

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
            Carcass,
            Idle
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
        public Graph<MapNode> graph;
        public Vector2 position;

        public bool eaten = false;
        public int maxFood;
        public int currentFood;
        public bool canRepoduce = false;

        protected Vector2 GraphDimensions
        {
            get
            {
                System.Numerics.Vector2 dimensions = graph.GetGraphDimensions();
                return new Vector2((int)dimensions.X, (int)dimensions.Y);
            }
        }

        public AI_Agent()
        {
        }

        public AI_Agent(Simulation sm, Graph<MapNode> graph, NeuralNetwork main)
        {
            this.graph = graph;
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
