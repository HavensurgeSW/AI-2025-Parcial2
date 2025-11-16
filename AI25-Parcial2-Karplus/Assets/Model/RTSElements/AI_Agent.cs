using KarplusParcial1.Graph;
using KarplusParcial1.Graph.Core;
using Model;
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
        public Brainframe BF;
        protected FSM<States, Flags> fsm;
        protected SimulationManager SM;
        public GraphView GV;

        protected Node<Vector2Int> graphPos = new Node<Vector2Int>();
        public Model.ModelVector3 pos = new ModelVector3(0, 0, 0);

        public bool eaten = false;
        public int maxFood;
        public int currentFood;

        public AI_Agent(SimulationManager sm, GraphView gv, Brainframe bf)
        {
            SM = sm;
            GV = gv;
            BF = bf;
            graphPos.SetCoordinate(new Vector2Int(0, 0));

            fsm = new FSM<States, Flags>(States.MoveToFood);
        }

        public AI_Agent(SimulationManager sm, GraphView gv, BrainModel model)
        {
            SM = sm;
            GV = gv;
            BF = model?.CreateBrain();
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

    public class MoveUtil
    {
        public float positiveHalf;
        public float negativeHalf;

        public Vector2Int GetDir(float x)
        {
            Vector2Int dir = new Vector2Int();
            if (x > positiveHalf)
            {
                dir = new Vector2Int(1, 0);
            }
            else if (x < positiveHalf && x > 0)
            {
                dir = new Vector2Int(-1, 0);
            }
            else if (x < 0 && x < negativeHalf)
            {
                dir = new Vector2Int(0, 1);
            }
            else if (x < negativeHalf)
            {
                dir = new Vector2Int(0, -1);
            }
            return dir;
        }
    }
}
