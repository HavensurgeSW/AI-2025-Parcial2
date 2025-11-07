using KarplusParcial1.Graph;
using KarplusParcial1.Graph.Core;
using Model;
using UnityEngine;
using Model.NeuralNet;

namespace KarplusParcial1.RTSElements
{

    public class Herbivore
    {
        public GraphView GV = new GraphView();
        Node<Vector2Int> graphPos = new Node<Vector2Int>();
        Node<Vector2Int> targetPos = new Node<Vector2Int>();
        public Model.ModelVector3 pos = new ModelVector3(0, 0, 0);

        #region FSM
        public enum State
        {
            MoveToTarget,
            Eating,
            Fleeing,
            Idle
        }
        public enum Flags
        {
            OnTargetReach,
            OnCarnivoreNear,
            OnSpawned
        }

        public FSM<State, Flags> herbivoreFSM;
        #endregion
        #region GEN-AL
        float fitness = 0;

        float[] inputs;
        public Genome moveTargetGenome;
        public NeuralNetwork moveTargetBrain;
        #endregion

        public void Start()
        {
            SetPosition(new Vector2Int(0,0));
            
            herbivoreFSM = new FSM<State, Flags>(State.MoveToTarget);
            //herbivoreFSM.AddState<HerbivoreIdle>(State.Idle);
            herbivoreFSM.AddState<HerbMoveToTarget>(State.MoveToTarget, onTickParameters: () => new object[] {moveTargetBrain, moveTargetGenome, inputs, fitness}, onEnterParameters: () => new object[] { graphPos, targetPos, GV });
            //herbivoreFSM.AddState<HerbivoreEatingState>(State.Eating, onTickParameters: () => new object[] { pos, Time.deltaTime }, onEnterParameters: () => new object[] { graphPos, targetPos, GV });
            //herbivoreFSM.AddState<HerbivoreFleeingState>(State.Fleeing, onTickParameters: () => new object[] { pos, Time.deltaTime }, onEnterParameters: () => new object[] { graphPos, targetPos, GV });
        }

        public void SetMoveBrain(Genome g, NeuralNetwork n) {
            moveTargetBrain = n;
            moveTargetGenome = g;
            inputs = new float[n.InputsCount];
            OnReset();
        }
        public void OnDestroy()
        {
        }
        public void OnReset() {
            fitness = 1;
        }
        public void SetPosition(Vector2Int pos) 
        { 
            graphPos.SetCoordinate(new Vector2Int((int)pos.x, (int)pos.y));
            this.pos = new ModelVector3((float)pos.x, (float)pos.y, 0);
        }
    }
}

