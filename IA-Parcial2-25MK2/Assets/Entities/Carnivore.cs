using IA_Library_MK2;
using IA_Library_MK2.Entities;
using IA_Library_MK2.Grid;
using IA_Library_MK2.NN;
using MKFinal.Entities;
using MKFinal.FSM.Core;
using MKFinal.Navigation.Graph;
using MKUtil;
using System;
using System.Collections.Generic;

public class Carnivore : AI_Agent
{
    public NeuralNetwork moveBrain;
    public NeuralNetwork eatBrain;

    public Genome moveGenome;
    public Genome eatGenome;

    public bool hasEaten = false;

    Vector2 NearestHerbPosition;
    Herbivore NearestHerb;

    public bool isEating = false;
    public int eatTurnsRemaining = 0;
    public int maxEating = 1;
    public int eatenCount = 0;
    public int killsCount = 0; 

    public Carnivore(
        Simulation sm,
        Graph<MapNode> graph,
        NeuralNetwork stateBrain,
        NeuralNetwork moveBrain,
        NeuralNetwork eatBrain) : base(sm, graph, stateBrain)
    {
        this.stateBrain = stateBrain;
        this.moveBrain = moveBrain;
        this.eatBrain = eatBrain;

        MKUtil.Vector2 dimensions = GraphDimensions;
        position = new MKUtil.Vector2(0, dimensions.y - 1);
        NearestHerbPosition = new MKUtil.Vector2(0, 0);
        NearestHerb = new Herbivore();

        fsm.AddState<CarnMoveState>(
            States.MoveToFood,
            onEnterParameters: () => new object[] { this.moveBrain, SM },
            onTickParameters: () => new object[]
            {
                moveBrain.outputs,
                position,
                NearestHerbPosition,
                (Action<MKUtil.Vector2>)MoveTo,
                GraphDimensions,
                NearestHerb,
                this,
                (Action)AskForTransition
            },
            onExitParameters: () => new object[] { SM }
        );

        fsm.AddState<CarnEatState>(
            States.Eating,
            onEnterParameters: () => new object[] { this.eatBrain, SM },
            onTickParameters: () => new object[]
            {
                eatBrain.outputs,
                position,
                NearestHerbPosition,
                this,
                NearestHerb,
                (Action)AskForTransition
            },
            onExitParameters: () => new object[] { SM }
        );

        fsm.SetTransition(States.MoveToFood, Flags.OnTransitionEat, States.Eating);
        fsm.SetTransition(States.Eating, Flags.OnTransitionMoveToEat, States.MoveToFood);
        fsm.ForceSetState(States.MoveToFood);
    }

    public override void Update(float deltaTime)
    {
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
        if (outputs == null) return;
        if (outputs.Length >= 1 && outputs[0] > 0.0f)
            fsm.Transition(Flags.OnTransitionMoveToEat);
        else if (outputs.Length >= 2 && outputs[1] > 0.0f)
            fsm.Transition(Flags.OnTransitionEat);
    }

    public override void AskForTransition()
    {
        if (stateBrain == null || stateBrain.outputs == null) return;
        float[] outputs = stateBrain.outputs;
        if (outputs[0] > 0.0f)
            fsm.Transition(Flags.OnTransitionMoveToEat);
        else if (outputs[0] < 0.0f)
            fsm.Transition(Flags.OnTransitionEat);
    }

    public override MKUtil.Vector2 GetNearestFoodPosition()
    {
        throw new NotImplementedException();
    }

    public override void MoveTo(MKUtil.Vector2 direction)
    {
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
        stateBrain?.ResetFitness();
        moveBrain?.ResetFitness();
        eatBrain?.ResetFitness();

        hasEaten = false;
        eaten = false;
        isEating = false;
        canRepoduce = false;

        eatTurnsRemaining = 0;
        eatenCount = 0;
        killsCount = 0;

        NearestHerbPosition = new MKUtil.Vector2(0, 0);
        NearestHerb = null;

        fsm.ForceSetState(States.MoveToFood);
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
    }

    public override void SetEatState(bool state)
    {
        
    }

    public override void SettingBrainUpdate(float deltaTime)
    {
        NearestHerbPosition = SM.GetNearestHerbivorePosition(position);
        NearestHerb = SM.GetHerbivoreByPosition(NearestHerbPosition);

        StateBrainUpdate();
        MoveBrainUpdate();
        EatBrainUpdate();
    }

    void StateBrainUpdate()
    {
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

    public override BehaviourActions GetOnEnterBehaviours(params object[] parameters)
    {
        brain = parameters[0] as NeuralNetwork;
        Simulation sim = parameters.Length > 1 ? parameters[1] as Simulation : null;

        positiveHalf = 0.5f;
        negativeHalf = -0.5f;
        previousDistance = float.PositiveInfinity;

        sim?.SetBrainActive(brain, true);
        return default;
    }

    public override BehaviourActions GetOnTickBehaviours(params object[] parameters)
    {
        BehaviourActions behaviour = new BehaviourActions();

        float[] outputs = parameters[0] as float[];
        Vector2 position = (Vector2)parameters[1];
        Vector2 nearHerbPos = (Vector2)parameters[2];
        var onMove = parameters[3] as Action<Vector2>;
        Vector2 mapSize = (Vector2)parameters[4];
        Herbivore herb = parameters[5] as Herbivore;
        Carnivore carn = parameters.Length > 6 ? parameters[6] as Carnivore : null;
        Action askForTransition = parameters.Length > 7 ? parameters[7] as Action : null;

        behaviour.AddMultiThreadableBehaviour(0, () =>
        {
            // If already on a dead herbivore, switch to eat state if carcass available
            if (herb != null && position.x == nearHerbPos.x && position.y == nearHerbPos.y)
            {
                if (herb.CanBeEaten())
                {
                    askForTransition?.Invoke();
                    return;
                }

                bool died = herb.ReceiveDamage();
                brain.fitnessReward += 10f;

                if (died)
                {
                    if (carn != null) carn.killsCount++; // lethal blow increments kill count
                    if (herb.CanBeEaten())
                        askForTransition?.Invoke();
                }
                return;
            }

            if (previousDistance == float.PositiveInfinity)
                previousDistance = MKMath.GetLinearDistanceFrom(position, nearHerbPos);

            int movementPerTurn = 0;
            if (outputs != null && outputs.Length > 0)
            {
                if (outputs[0] > positiveHalf) movementPerTurn = 2;
                else if (outputs[0] > 0) movementPerTurn = 1;
            }

            float aux = -1;
            int auxResult = 0;
            if (outputs != null)
            {
                for (int i = 1; i < outputs.Length; i++)
                {
                    if (outputs[i] > aux)
                    {
                        aux = outputs[i];
                        auxResult = i;
                    }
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
                position = newPos;

                if ((newPos.x == minX && dir.x < 0) || (newPos.x == maxX && dir.x > 0) ||
                    (newPos.y == minY && dir.y < 0) || (newPos.y == maxY && dir.y > 0))
                {
   
                    brain.fitnessReward -= 20.0f;
                    brain.fitnessMultiplier -= 0.1f;
                    if (brain.fitnessMultiplier < 0f) brain.fitnessMultiplier = 0f;
                    break;
                }

                float distanceFromHerb = MKMath.GetLinearDistanceFrom(newPos, nearHerbPos);
                float delta = previousDistance - distanceFromHerb;

                if (delta > 0f)
                {
                    brain.fitnessReward += 10.0f;
                    brain.fitnessMultiplier += 0.10f;
                }
                else if (delta < 0f)
                {
                    brain.fitnessMultiplier -= 0.05f;
                    if (brain.fitnessMultiplier < 0f) brain.fitnessMultiplier = 0f;
                }

                previousDistance = distanceFromHerb;

                
            }
        });
        return behaviour;
    }

    public override BehaviourActions GetOnExitBehaviours(params object[] parameters)
    {
        Simulation sim = parameters.Length > 1 ? parameters[1] as Simulation : null;
        sim?.SetBrainActive(brain, false);
        return default;
    }
}

public class CarnEatState : State
{
    NeuralNetwork brain;
    Simulation sim;
    public override BehaviourActions GetOnEnterBehaviours(params object[] parameters)
    {
        brain = parameters[0] as NeuralNetwork;
        sim = parameters.Length > 1 ? parameters[1] as Simulation : null;
        sim?.SetBrainActive(brain, true);
        return default;
    }

    public override BehaviourActions GetOnTickBehaviours(params object[] parameters)
    {
        BehaviourActions behaviour = new BehaviourActions();

        float[] outputs = parameters[0] as float[];
        Vector2 position = (Vector2)parameters[1];
        Vector2 nearFoodPos = (Vector2)parameters[2];
        Carnivore carn = parameters.Length > 3 ? parameters[3] as Carnivore : null;
        Herbivore herb = parameters.Length > 4 ? parameters[4] as Herbivore : null;
        Action askForTransition = parameters.Length > 5 ? parameters[5] as Action : null;

        behaviour.AddMultiThreadableBehaviour(0, () =>
        {
            if (carn == null) return;
            Herbivore herbAtPos = sim?.GetHerbivoreByPosition(carn.position);

            if (carn.isEating)
            {
                carn.canRepoduce = true;
                carn.eatTurnsRemaining--;
                brain.fitnessReward += 20f;
                if (carn.eatTurnsRemaining <= 0)
                {
                    carn.isEating = false;
                    carn.eatenCount++;
                    carn.hasEaten = true;
                    if (herbAtPos != null)
                        herbAtPos.canBeEatenByScav = true;
                    askForTransition?.Invoke();
                }
                return;
            }

            if (outputs != null && outputs.Length > 0 && outputs[0] > 0f && herbAtPos != null && herbAtPos.CanBeEaten())
            {
                carn.isEating = true;
                carn.eatTurnsRemaining = carn.maxEating;
                carn.eatTurnsRemaining--;
                brain.fitnessReward += 20f;
                if (carn.eatTurnsRemaining <= 0)
                {
                    carn.isEating = false;
                    carn.eatenCount++;
                    carn.hasEaten = true;
                    if (herbAtPos != null)
                        herbAtPos.canBeEatenByScav = true;
                    askForTransition?.Invoke();
                }
            }
        });
        return behaviour;
    }

    public override BehaviourActions GetOnExitBehaviours(params object[] parameters)
    {
        Simulation sim = parameters.Length > 1 ? parameters[1] as Simulation : null;
        sim?.SetBrainActive(brain, false);
        return default;
    }
}