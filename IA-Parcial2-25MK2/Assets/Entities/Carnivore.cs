using UnityEngine;
using System;
using IA_Library_MK2.Entities;
using IA_Library_MK2.NN;
using IA_Library_MK2.Grid;
using IA_Library_MK2;


public class Carnivore : AI_Agent
{

    public NeuralNetwork moveBrain;
    public NeuralNetwork eatBrain;

    public Genome moveGenome;
    public Genome eatGenome;

    public bool hasEaten = false;

    public Carnivore(Simulation sm, MKGrid grid, NeuralNetwork stateBrain, NeuralNetwork moveBrain, NeuralNetwork eatBrain) : base(sm, grid, stateBrain)
    {
        SM = sm;
        this.grid = grid;
        this.stateBrain = stateBrain;
        this.moveBrain = moveBrain;
        this.eatBrain = eatBrain;
        
    }
    public override void Update(float deltaTime)
    {
        //fsm.Tick();
    }
    public override void ApplyFitness()
    {
        moveBrain.ApplyFitness();
        eatBrain.ApplyFitness();

        stateBrain.fitnessMultiplier = 1.0f;
        stateBrain.fitnessReward = 0.0f;
        stateBrain.fitnessReward += eatBrain.fitnessReward + moveBrain.fitnessReward;

        stateBrain.fitnessMultiplier += eatBrain.fitnessMultiplier + moveBrain.fitnessMultiplier;
        stateBrain.ApplyFitness();
    }

    public override void ChooseNextState(float[] outputs)
    {
        throw new System.NotImplementedException();
    }

    public override MKUtil.Vector2 GetNearestFoodPosition()
    {
        throw new System.NotImplementedException();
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
        position.y = 0;

        stateBrain.ResetFitness();
        moveBrain.ResetFitness();
        eatBrain.ResetFitness();

        fsm.ForcedState(States.MoveToFood);
    }

    public override void SetBrain(Genome genome, NeuralNetwork brain)
    {
        throw new System.NotImplementedException();
    }

    public override void SetEatState(bool state)
    {
        throw new System.NotImplementedException();
    }

    public override void SettingBrainUpdate(float deltaTime)
    {
        MoveBrainUpdate();
        EatBrainUpdate();
    }

    void MoveBrainUpdate() {
        float[] moveInputs = new float[moveBrain.inputsCount];
        for (int i = 0; i < moveInputs.Length; i++) moveInputs[i] = 0f;
        MKUtil.Vector2 nearestHerb = SM.GetNearestHerbivorePosition(position);

        moveInputs[0] = position.x;
        moveInputs[1] = position.y;

        moveInputs[2] = nearestHerb.x;
        moveInputs[3] = nearestHerb.y;

        moveBrain.inputs = moveInputs;
    }

    void EatBrainUpdate() {
        float[] eatInputs = new float[eatBrain.inputsCount];
        for (int i = 0; i < eatInputs.Length; i++) eatInputs[i] = 0f;
        MKUtil.Vector2 nearestHerb = SM.GetNearestHerbivorePosition(position);

        eatInputs[0] = position.x;
        eatInputs[1] = position.y;
        
        eatInputs[2] = nearestHerb.x;
        eatInputs[3] = nearestHerb.y;
        eatInputs[4] = hasEaten ? 1 : -1;

        eatBrain.inputs = eatInputs;
    }





}
