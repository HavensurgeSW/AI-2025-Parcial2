using IA_Library_MK2;
using IA_Library_MK2.Entities;
using IA_Library_MK2.FSM;
using IA_Library_MK2.Grid;
using IA_Library_MK2.NN;
using MKUtil;
using System;

public class Carnivore : AI_Agent
{

    public NeuralNetwork moveBrain;
    public NeuralNetwork eatBrain;

    public Genome moveGenome;
    public Genome eatGenome;

    public bool hasEaten = false;

    Vector2 NearestHerbPosition;
    Herbivore NearestHerb;

    public Carnivore(Simulation sm, MKGrid grid, NeuralNetwork stateBrain, NeuralNetwork moveBrain, NeuralNetwork eatBrain) : base(sm, grid, stateBrain)
    {
        SM = sm;
        this.grid = grid;
        this.stateBrain = stateBrain;
        this.moveBrain = moveBrain;
        this.eatBrain = eatBrain;
        position = new MKUtil.Vector2(0, grid.gridSize.y - 1);
        NearestHerbPosition = new MKUtil.Vector2(0, 0);
        NearestHerb = new Herbivore();

        fsm.AddBehaviour<CarnMoveState>(
            States.MoveToFood,
            onEnterParameters: () => new object[] { this.moveBrain, SM },
            onTickParameters: () => new object[]
            {
                moveBrain.outputs, position, NearestHerbPosition, (Action<MKUtil.Vector2>)MoveTo, grid.gridSize, NearestHerb
            },
            onExitParameters: () => new object[] { SM }
        );

        fsm.AddBehaviour<CarnEatState>(
            States.Eating,
            onEnterParameters: () => new object[] { this.eatBrain, SM },
            onTickParameters: () => new object[]
            {
                eatBrain.outputs, position, NearestHerbPosition, hasEaten, 0, 2,
                (Action<bool>)((bool eaten) => { hasEaten = eaten; }),
                (Action<int>)((int count) => { }),
                NearestHerb
            },
            onExitParameters: () => new object[] {SM }
        );

        //HACER TRANSICIONES
        fsm.SetTransition(States.MoveToFood, Flags.OnTransitionEat, States.Eating);
        fsm.SetTransition(States.Eating, Flags.OnTransitionMoveToEat, States.MoveToFood);

        fsm.ForcedState(States.MoveToFood);

    }
    public override void Update(float deltaTime)
    {
        ChooseNextState(stateBrain.outputs);
        fsm.Tick();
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
        if (outputs[0] > 0.0f)
        {
            fsm.Transition(Flags.OnTransitionMoveToEat);
        }
        else if (outputs[1] > 0.0f)
        {
            fsm.Transition(Flags.OnTransitionEat);
        }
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
        stateBrain.ResetFitness();
        moveBrain.ResetFitness();
        eatBrain.ResetFitness();

        hasEaten = false;

        fsm.ForcedState(States.MoveToFood);
    }

    public override void SetBrain(Genome genome, NeuralNetwork brain)
    {
        if (brain == moveBrain)
        {
            moveGenome = genome;
            if (!ReferenceEquals(moveBrain, brain))
                moveBrain = brain;
        }
        else if (brain == eatBrain)
        {
            eatGenome = genome;
            if (!ReferenceEquals(eatBrain, brain))
                eatBrain = brain;
        }
        // stateBrain intentionally ignored (no genome field defined). Add handling if needed later.
    }

    public override void SetEatState(bool state)
    {
        //throw new System.NotImplementedException();
    }

    public override void SettingBrainUpdate(float deltaTime)
    {
        NearestHerbPosition = SM.GetNearestHerbivorePosition(position);
        NearestHerb = SM.GetHerbivoreByPosition(NearestHerbPosition);

        StateBrainUpdate();
        MoveBrainUpdate();
        EatBrainUpdate();
    }

    void StateBrainUpdate() {
        float[] stateInputs = new float[stateBrain.inputsCount];
        for (int i = 0; i < stateInputs.Length; i++) stateInputs[i] = 0f;
        stateInputs[0] = position.x;
        stateInputs[1] = position.y;
        stateInputs[2] = NearestHerbPosition.x;
        stateInputs[3] = NearestHerbPosition.y;
        stateInputs[4] = hasEaten ? 1 : -1;

        stateBrain.inputs = stateInputs;
    }

    void MoveBrainUpdate()
    {
        float[] moveInputs = new float[moveBrain.inputsCount];
        for (int i = 0; i < moveInputs.Length; i++) moveInputs[i] = 0f;

        moveInputs[0] = position.x;
        moveInputs[1] = position.y;

        moveInputs[2] = NearestHerbPosition.x;
        moveInputs[3] = NearestHerbPosition.y;

        moveBrain.inputs = moveInputs;
    }

    void EatBrainUpdate()
    {
        float[] eatInputs = new float[eatBrain.inputsCount];
        for (int i = 0; i < eatInputs.Length; i++) eatInputs[i] = 0f;

        eatInputs[0] = position.x;
        eatInputs[1] = position.y;
        eatInputs[2] = NearestHerbPosition.x;
        eatInputs[3] = NearestHerbPosition.y;
        eatInputs[4] = hasEaten ? 1 : -1;

        eatBrain.inputs = eatInputs;
    }
}


public class CarnMoveState : State
{
    NeuralNetwork brain;
    float positiveHalf;
    float negativeHalf;
    MoveUtil moveUtil = new MoveUtil();
    float previousDistance;

    public override BehavioursActions GetOnEnterBehaviour(params object[] parameters)
    {
        brain = parameters[0] as NeuralNetwork;
        Simulation sim = parameters.Length > 1 ? parameters[1] as Simulation : null;

        positiveHalf = 0.5f;
        negativeHalf = -0.5f;
        previousDistance = float.PositiveInfinity;

        sim?.SetBrainActive(brain, true);
        return default;
    }

    public override BehavioursActions GetTickBehaviour(params object[] parameters)
    {
        BehavioursActions behaviour = new BehavioursActions();

        float[] outputs = parameters[0] as float[];
        Vector2 position = (Vector2)parameters[1];
        Vector2 nearHerbPos = (Vector2)parameters[2];
        var onMove = parameters[3] as Action<Vector2>;
        Vector2 mapSize = (Vector2)parameters[4];
        Herbivore herb = parameters[5] as Herbivore;

        behaviour.AddMultitreadableBehaviours(0, () =>
        {
            int movementPerTurn = 0;
            if (outputs[0] > positiveHalf) movementPerTurn = 2;
            else if (outputs[0] > negativeHalf && outputs[0]<positiveHalf) movementPerTurn = 1;
            else if (outputs[0] >= -1) movementPerTurn = 0;

            float aux = -1;
            int auxResult = 0;
            for (int i = 1; i < outputs.Length; i++)
            {
                if (outputs[i] > aux)
                {
                    aux = outputs[i];
                    auxResult = i;
                }
            } 

            Vector2 dir = moveUtil.GetDirOnOutput(auxResult);

            int minX = 0;
            int minY = 0;
            int maxX = Math.Max(0, mapSize.x - 1);
            int maxY = Math.Max(0, mapSize.y - 1);

            for (int i = 0; i < movementPerTurn; i++)
            {
                Vector2 newPos = new Vector2(position.x + dir.x, position.y + dir.y);
                newPos.x = MKMath.Clamp(newPos.x, minX, maxX);
                newPos.y = MKMath.Clamp(newPos.y, minY, maxY);

                onMove?.Invoke(dir);

                if ((newPos.x == minX && dir.x < 0) || (newPos.x == maxX && dir.x > 0) ||
                    (newPos.y == minY && dir.y < 0) || (newPos.y == maxY && dir.y > 0))
                {
                    brain.fitnessReward -= 1f;
                    break;
                }

                float distanceFromPlant = MKMath.GetLinearDistanceFrom(newPos, nearHerbPos);

                if (previousDistance == float.PositiveInfinity)
                    previousDistance = MKMath.GetLinearDistanceFrom(position, nearHerbPos);

                float delta = previousDistance - distanceFromPlant;

                brain.fitnessReward += delta * 5f;

                if (Math.Abs(delta) < 0.001f)
                    brain.fitnessReward -= 0.5f;

                int remainingDx = Math.Abs(nearHerbPos.x - newPos.x);
                int remainingDy = Math.Abs(nearHerbPos.y - newPos.y);
                if (remainingDx > 0 && dir.x == 0) brain.fitnessReward -= 0.5f;
                if (remainingDy > 0 && dir.y == 0) brain.fitnessReward -= 0.3f;

                previousDistance = distanceFromPlant;

                if (newPos.x == nearHerbPos.x && newPos.y == nearHerbPos.y)
                {
                    brain.fitnessReward += 10f / (1 + i);
                    herb.ReceiveDamage();
                    break;
                }
            }

            brain.fitnessReward -= 0.25f;
        });
        return behaviour;
    }

    public override BehavioursActions GetOnExitBehaviour(params object[] parameters)
    {
        Simulation sim = parameters.Length > 1 ? parameters[0] as Simulation : null;
        sim?.SetBrainActive(brain, false);
        return default;
    }
}

public class CarnEatState : State
{
    NeuralNetwork brain;
    Simulation sim;
    public override BehavioursActions GetOnEnterBehaviour(params object[] parameters)
    {
        brain = parameters[0] as NeuralNetwork;
        sim = parameters[1] as Simulation;
        sim?.SetBrainActive(brain, true);
        return default;
    }
    public override BehavioursActions GetTickBehaviour(params object[] parameters)
    {
        BehavioursActions behaviour = new BehavioursActions();

        float[] outputs = parameters[0] as float[];
        Vector2 position = (Vector2)parameters[1];
        Vector2 nearFoodPos = (Vector2)parameters[2];
        bool hasEatenEnoughFood = (bool)parameters[3];
        int counterEating = (int)parameters[4];
        int maxEating = (int)parameters[5];
        var onHasEatenEnoughFood = parameters[6] as Action<bool>;
        var onEaten = parameters[7] as Action<int>;
        Herbivore herbivore = parameters[8] as Herbivore;

        behaviour.AddMultitreadableBehaviours(0, () =>
        {
            if (outputs[0] >= 0f)
            {
                if (position.x == nearFoodPos.x && position.y== nearFoodPos.y && !hasEatenEnoughFood)
                {
                if (herbivore.CanBeEaten())
                    {
                        herbivore.ReceiveDamage();
                        onEaten(++counterEating);
                        brain.fitnessReward += 30;
                        brain.fitnessMultiplier += 0.30f;
                        if (counterEating >= maxEating)
                        {
                            brain.fitnessReward += 60;
                            brain.fitnessMultiplier += 0.10f;
                            onHasEatenEnoughFood.Invoke(true);
                        }
                    }
                }
                else if (position.x != nearFoodPos.x || position.y != nearFoodPos.y)
                {
                    brain.fitnessMultiplier -= 0.05f;
                }
            }
            else
            {
                if (position.x == nearFoodPos.x && position.y == nearFoodPos.y && !hasEatenEnoughFood)
                {
                    brain.fitnessMultiplier -= 0.05f;
                }
                else if (hasEatenEnoughFood)
                {
                    brain.fitnessMultiplier += 0.10f;
                }
            }
        });
        return behaviour;
    }
    public override BehavioursActions GetOnExitBehaviour(params object[] parameters)
    {
        Simulation sim = parameters.Length > 1 ? parameters[0] as Simulation : null;
        sim?.SetBrainActive(brain, false);
        return default;
    }
}