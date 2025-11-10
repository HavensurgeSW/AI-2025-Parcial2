using KarplusParcial1.FSM.States;
using KarplusParcial1.Graph;
using Model;
using Model.NeuralNet;
using System;
using System.Collections.Generic;
using UnityEngine;


namespace KarplusParcial1.RTSElements
{

    public class Herbivore : AI_Agent
    {
        int maxMovesPerTurn = 3;
        int maxLives = 2;

        public NeuralNetwork moveToFoodBrain;
        public NeuralNetwork moveToEscapeBrain;
        public NeuralNetwork eatFoodBrain;

        private List<Vector2Int> nearbyCarn = new List<Vector2Int>();
        private List<Vector2Int> nearbyFood = new List<Vector2Int>();
        private Vector2Int nearestFoodPosition;
        private Food nearestFood;

        public Herbivore(SimulationManager sm, GraphView gv, NeuralNetwork nn,
                NeuralNetwork moveToFoodBrain, NeuralNetwork moveToEscapeBrain, NeuralNetwork eatFoodBrain) 
            : base(sm, gv, nn)
        {
            GV = gv;
            SM = sm;
            brain = nn;
            graphPos.SetCoordinate(new Vector2Int(0, 0));

            this.moveToFoodBrain = moveToFoodBrain;
            this.moveToEscapeBrain = moveToEscapeBrain;
            this.eatFoodBrain = eatFoodBrain;

            Action<Vector2Int> onMove;
            Action<bool> onEatenFood;
            Action<int> onEat;
            onMove = SetPosition;


            fsm.AddState<HerbMoveToFoodState>(States.MoveToFood, 
                onTickParameters: () => new object[] {this.moveToFoodBrain, graphPos},
                onEnterParameters:()=> new object[] {this.moveToFoodBrain, graphPos, nearbyFood, onMove, nearestFood}
            );

        }

        public void OnDestroy()
        {
        }
        public void OnReset() {
            
        }
        public void SetPosition(Vector2Int pos) 
        { 
            graphPos.SetCoordinate(new Vector2Int((int)pos.x, (int)pos.y));
            this.pos = new ModelVector3((float)pos.x, (float)pos.y, 0);
        }

        public override void Reset()
        {
            //Resetear fitness de cerebros
            currentFood = 0;
            eaten = false;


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
            throw new System.NotImplementedException();
        }

        public override void SetEatState(bool state)
        {
            throw new System.NotImplementedException();
        }

        public override void ApplyFitness()
        {
            throw new System.NotImplementedException();
        }
    }
}

