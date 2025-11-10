using KarplusParcial1.Graph;
using KarplusParcial1.Graph.Core;
using KarplusParcial1.RTSElements;
using Model;
using Model.NeuralNet;
using UnityEngine;

namespace KarplusParcial1.RTSElements
{
    public abstract class AI_Agent
    {
        public enum States
        {
            MoveToFood,
            MoveEscape,
            Eat,
            Death,
            Corpse
        }

        public enum Flags
        {
            None,
            OnTransitionMoveToEat,
            OnTransitionMoveEscape,
            OnTransitionEat,
            OnTransitionDeath,
            OnTransitionCorpse,
        }

        public NeuralNetwork brain;
        protected FSM<States, Flags> fsm;
        protected SimulationManager SM;
        protected GraphView GV;

        protected Node<Vector2Int> graphPos = new Node<Vector2Int>();
        public Model.ModelVector3 pos = new ModelVector3(0, 0, 0);

        public bool eaten = false;
        public int maxFood;
        public int currentFood;

        public AI_Agent(SimulationManager sm, GraphView gv, NeuralNetwork nn)
        {
            SM = sm;
            GV = gv;
            brain = nn;
            graphPos.SetCoordinate(new Vector2Int(0, 0));

            fsm = new FSM<States, Flags>(States.MoveToFood);
        }

        public abstract void Reset();
        public abstract void Update(float deltaTime);
        public abstract void ChooseNextState(float[] outputs);
        public abstract void MoveTo(Vector2Int direction);
        public abstract Vector2Int GetNearestFoodPosition();
        public abstract void SettingBrainUpdate(float deltaTime);
        public abstract void SetEatState(bool state);
        public abstract void ApplyFitness();

    }
}
