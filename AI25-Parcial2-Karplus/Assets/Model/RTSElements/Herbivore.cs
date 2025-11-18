using KarplusParcial1.Graph;
using Model;
using System;
using System.Collections.Generic;
using UnityEngine;

public class NeuralNetwork { 
}

namespace KarplusParcial1.RTSElements
{
    public class Herbivore : AI_Agent
    {
        int maxMovesPerTurn = 3;
        int maxLives = 2;

        public Brainframe moveToFoodBrain = new Brainframe(0, new int[] { 0 }, 0);
        public Brainframe moveToEscapeBrain;
        public Brainframe eatFoodBrain;

        private List<Vector2Int> nearbyCarn = new List<Vector2Int>();
        private List<Vector2Int> nearbyFood = new List<Vector2Int>();
        private Vector2Int nearestFoodPosition;
        private Food nearestFood;

        // track best (minimum) distance to any food during the current epoch
        private float bestDistance = float.MaxValue;

        // fitness value computed at epoch end
        public float Fitness { get; private set; } = 0f;

        // Pending move is set by states during FSM.Tick and applied by SimulationManager before the next ECS tick.
        private Vector2Int pendingMove;
        private bool moveRequested = false;

        public Herbivore(SimulationManager sm, GraphView gv, Brainframe bf,
                Brainframe moveToFoodBrain, Brainframe moveToEscapeBrain, Brainframe eatFoodBrain) 
            : base(sm, gv, bf)
        {
            GV = gv;
            SM = sm;
            BF = bf;
            graphPos.SetCoordinate(new Vector2Int(0, 0));

            this.moveToFoodBrain = moveToFoodBrain;
            this.moveToEscapeBrain = moveToEscapeBrain;
            this.eatFoodBrain = eatFoodBrain;

            Action<Vector2Int> onMove;
            Action<bool> onEatenFood;
            Action<int> onEat;

            // IMPORTANT: states should set the pending move instead of immediately moving the agent.
            // This lets SimulationManager apply moves on the main loop before the next ECS tick.
            onMove = SetPendingMove;

            // pass the Brainframe itself to tick so state can call brain.GetOutputs() each tick
            // --- <== HERE: include GV.mapSize so the state knows the map bounds
            fsm.AddState<HerbMoveToFoodState>(States.MoveToFood, 
                onTickParameters: () => new object[] { this.moveToFoodBrain, graphPos, GV != null ? GV.mapSize : new Vector2Int(0,0) },
                onEnterParameters: ()=> new object[] { this.moveToFoodBrain, graphPos, nearbyFood, onMove, nearestFood, GV != null ? GV.mapSize : new Vector2Int(0,0) },
                onExitParameters: () => new object[] { this.moveToFoodBrain }
            );

            fsm.ForceSetState(States.MoveToFood);
        }

        public void OnDestroy()
        {
        }
        public void OnReset() {
        }

        // Called by SimulationManager when applying pending moves on the main thread
        public void ApplyPendingMove()
        {     
            if (!moveRequested) return;

            SetPosition(pendingMove);

            // clear pending state
            pendingMove = new Vector2Int(0, 0);
            moveRequested = false;
        }

        // Called by states to request a move that will be applied later by SimulationManager
        public void SetPendingMove(Vector2Int pos)
        {          
            pendingMove = pos;
            moveRequested = true;
        }

        public void SetPosition(Vector2Int pos) 
        { 
            graphPos.SetCoordinate(new Vector2Int((int)pos.x, (int)pos.y));
            this.pos = new ModelVector3((float)pos.x, (float)pos.y, 0);
        }

        public override void Reset()
        {
            currentFood = 0;
            eaten = false;

            // reset epoch-tracking fitness state
            bestDistance = float.MaxValue;
            Fitness = 0f;

            fsm.ForceSetState(States.MoveToFood);
        }

        public override void Update(float deltaTime)
        {
            fsm.Tick();
        }

        public override void ChooseNextState(float[] outputs)
        {
            throw new System.NotImplementedException();
        }

        public override void MoveTo(Vector2Int direction)
        {
            graphPos.SetCoordinate(new Vector2Int((int)pos.X, (int)pos.Y));
            this.pos = new ModelVector3((float)pos.X, (float)pos.Y, 0);
        }

        public override Vector2Int GetNearestFoodPosition()
        {
            throw new System.NotImplementedException();
        }

        public override void SettingBrainUpdate(float deltaTime)
        {
            if (moveToFoodBrain != null && moveToFoodBrain.InputCount > 0)
            {
                float[] inputs = new float[moveToFoodBrain.InputCount];
                for (int i = 0; i < inputs.Length; i++) inputs[i] = 0f;

                inputs[0] = graphPos.GetCoordinate().x;
                inputs[1] = graphPos.GetCoordinate().y;
                GV.TryGetNearestPlantAt(graphPos.GetCoordinate(), out Vector2Int nearestFood);
                inputs[2] = nearestFood.x;
                inputs[3] = nearestFood.y;
                moveToFoodBrain.SetInputs(inputs);

                // update bestDistance (closest approach during the epoch)
                if (nearestFood != null)
                {
                    float dist = Vector2.Distance(new Vector2(graphPos.GetCoordinate().x, graphPos.GetCoordinate().y),
                                                  new Vector2(nearestFood.x, nearestFood.y));
                    bestDistance = Mathf.Min(bestDistance, dist);
                }
            }

            if (BF != null && BF.InputCount > 0)
            {
                float[] mainInputs = new float[BF.InputCount];
                for (int i = 0; i < mainInputs.Length; i++) mainInputs[i] = 0f;
                BF.SetInputs(mainInputs);
            }
        }

        public override void SetEatState(bool state)
        {
            throw new System.NotImplementedException();
        }

        public override void ApplyFitness()
        {
            // compute fitness from bestDistance observed during the epoch
            if (bestDistance == float.MaxValue)
            {
                // never saw a food point => zero fitness
                Fitness = 0f;
            }
            else
            {
                // inverse-distance scoring: closer -> higher fitness in (0,1]
                Fitness = 1f / (1f + bestDistance);
            }
        }
    }
}

