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

    private Herbivore previousTarget;
    private Vector2 previousTargetPosition;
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
            onTickParameters: () => new object[]{
                moveBrain.outputs,
                position,
                NearestHerbPosition,
                (Action<MKUtil.Vector2>)MoveTo,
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
        fsm.Transition(outputs[0] > 0f ? Flags.OnTransitionMoveToEat : Flags.OnTransitionEat);
    }

    public override void AskForTransition()
    {
        fsm.Transition(stateBrain.outputs[0] > 0f ? Flags.OnTransitionMoveToEat : Flags.OnTransitionEat);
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

    private void SetNormalizedTargetInputs(float[] inputs)
    {
        Vector2 dimensions = GraphDimensions;
        float maxX = Math.Max(1f, dimensions.x - 1f);
        float maxY = Math.Max(1f, dimensions.y - 1f);

        inputs[0] = position.x / maxX;
        inputs[1] = position.y / maxY;
        inputs[2] = (NearestHerbPosition.x - position.x) / maxX;
        inputs[3] = (NearestHerbPosition.y - position.y) / maxY;
    }

    void StateBrainUpdate()
    {
        float[] stateInputs = new float[stateBrain.inputsCount];
        SetNormalizedTargetInputs(stateInputs);

        if (stateInputs.Length > 4)
            stateInputs[4] = hasEaten ? 1f : -1f;

        stateBrain.inputs = stateInputs;
    }

    void MoveBrainUpdate()
    {
        float[] moveInputs = new float[moveBrain.inputsCount];
        SetNormalizedTargetInputs(moveInputs);
        moveBrain.inputs = moveInputs;
    }

    void EatBrainUpdate()
    {
        float[] eatInputs = new float[eatBrain.inputsCount];
        SetNormalizedTargetInputs(eatInputs);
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
    Herbivore previousTarget;
    Vector2 previousTargetPosition;

    private const float CarnivoreProgressRewardScale = 0.25f;
    private const float MaxCarnivoreProgressReward = 0.25f;

    public override BehaviourActions GetOnEnterBehaviours(params object[] parameters)
    {
        brain = parameters[0] as NeuralNetwork;
        Simulation simulation = parameters.Length > 1 ? parameters[1] as Simulation : null;

        positiveHalf = 0.5f;
        negativeHalf = -0.5f;
        previousDistance = float.PositiveInfinity;
        previousTarget = null;
        previousTargetPosition = new MKUtil.Vector2(0, 0);

        simulation?.SetBrainActive(brain, true);
        return default;
    }

    public override BehaviourActions GetOnTickBehaviours(params object[] parameters)
    {
        BehaviourActions behaviour = new BehaviourActions();

        float[] outputs = parameters[0] as float[];
        Vector2 position = (Vector2)parameters[1];
        Vector2 nearestHerbPosition = (Vector2)parameters[2];
        Action<MKUtil.Vector2> onMove = parameters[3] as Action<MKUtil.Vector2>;
        Herbivore herbivore = parameters[4] as Herbivore;
        Carnivore carnivore = parameters.Length > 5 ? parameters[5] as Carnivore : null;
        Action askForTransition = parameters.Length > 6 ? parameters[6] as Action : null;

        behaviour.AddMultiThreadableBehaviour(0, () =>
        {
            if (carnivore != null)
                position = carnivore.position;

            if (TryHandleHerbContact(herbivore, carnivore, askForTransition))
                return;

            if (herbivore != null)
            {
                bool targetChanged = !object.ReferenceEquals(previousTarget, herbivore);
                bool targetMoved =
                    previousTargetPosition.x != nearestHerbPosition.x ||
                    previousTargetPosition.y != nearestHerbPosition.y;

                if (targetChanged ||
                    targetMoved ||
                    previousDistance == float.PositiveInfinity)
                {
                    previousDistance =
                        MKMath.GetLinearDistanceFrom(position, nearestHerbPosition);
                }

                previousTarget = herbivore;
                previousTargetPosition = nearestHerbPosition;
            }
            else
            {
                previousTarget = null;
                previousDistance = float.PositiveInfinity;
            }

            int movementPerTurn = 0;

            if (outputs != null && outputs.Length > 0)
            {
                if (outputs[0] > positiveHalf)
                    movementPerTurn = 2;
                else if (outputs[0] > 0f)
                    movementPerTurn = 1;
            }

            float highestDirectionOutput = -1f;
            int directionIndex = 0;

            if (outputs != null)
            {
                for (int i = 1; i < outputs.Length; i++)
                {
                    if (outputs[i] > highestDirectionOutput)
                    {
                        highestDirectionOutput = outputs[i];
                        directionIndex = i;
                    }
                }
            }

            Vector2 direction = moveUtil.GetDirOnOutput(directionIndex);

            for (int i = 0; i < movementPerTurn; i++)
            {
                Vector2 previousPosition = position;
                onMove?.Invoke(direction);

                if (carnivore == null)
                    break;

                position = carnivore.position;

                if (position.x == previousPosition.x &&
                    position.y == previousPosition.y)
                {
                    brain.fitnessReward -= 20f;
                    brain.fitnessMultiplier = Math.Max(
                        0f,
                        brain.fitnessMultiplier - 0.1f);
                    break;
                }

                if (herbivore != null)
                {
                    float distanceFromHerb =
                        MKMath.GetLinearDistanceFrom(position, nearestHerbPosition);
                    float delta = previousDistance - distanceFromHerb;

                    float progressReward = delta * CarnivoreProgressRewardScale;
                    progressReward = Math.Max(
                        -MaxCarnivoreProgressReward,
                        Math.Min(MaxCarnivoreProgressReward, progressReward));

                    brain.fitnessReward += progressReward;
                    previousDistance = distanceFromHerb;
                }

                if (TryHandleHerbContact(herbivore, carnivore, askForTransition))
                    break;
            }
        });

        return behaviour;
    }

    private bool TryHandleHerbContact(
        Herbivore herbivore,
        Carnivore carnivore,
        Action askForTransition)
    {
        if (herbivore == null ||
            carnivore == null ||
            carnivore.position.x != herbivore.position.x ||
            carnivore.position.y != herbivore.position.y)
        {
            return false;
        }

        if (herbivore.CanBeEaten())
        {
            askForTransition?.Invoke();
            return true;
        }

        bool died = herbivore.ReceiveDamage();
        brain.fitnessReward += 10f;

        if (died)
        {
            carnivore.killsCount++;

            if (herbivore.CanBeEaten())
                askForTransition?.Invoke();
        }

        return true;
    }

    public override BehaviourActions GetOnExitBehaviours(params object[] parameters)
    {
        Simulation simulation = parameters.Length > 1 ? parameters[1] as Simulation : null;
        simulation?.SetBrainActive(brain, false);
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