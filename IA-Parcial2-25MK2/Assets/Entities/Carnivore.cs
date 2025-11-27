using IA_Library_MK2;
using IA_Library_MK2.Entities;
using IA_Library_MK2.FSM;
using IA_Library_MK2.Grid;
using IA_Library_MK2.NN;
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

    // Persistent eating fields
    public bool isEating = false;
    public int eatTurnsRemaining = 0;
    public int maxEating = 1; // carnivore spends one turn eating a killed herb
    public int eatenCount = 0;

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
                moveBrain.outputs, position, NearestHerbPosition, (Action<MKUtil.Vector2>)MoveTo, grid.gridSize, NearestHerb, this, (Action)AskForTransition
            },
            onExitParameters: () => new object[] { SM }
        );

        fsm.AddBehaviour<CarnEatState>(
            States.Eating,
            onEnterParameters: () => new object[] { this.eatBrain, SM },
            onTickParameters: () => new object[]
            {
                eatBrain.outputs, position, NearestHerbPosition, this, NearestHerb, (Action)AskForTransition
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
        // no longer call ChooseNextState each tick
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
        // kept for compatibility but no longer invoked from Update
        if (outputs == null) return;
        if (outputs.Length >= 1 && outputs[0] > 0.0f)
        {
            fsm.Transition(Flags.OnTransitionMoveToEat);
        }
        else if (outputs.Length >= 2 && outputs[1] > 0.0f)
        {
            fsm.Transition(Flags.OnTransitionEat);
        }
    }

    // New: called by states when conditions occur (reached target, finished eating, etc.)
    public override void AskForTransition()
    {
        if (stateBrain == null || stateBrain.outputs == null) return;

        float[] outputs = stateBrain.outputs;
        if (outputs[0] > 0.0f)
        {
            fsm.Transition(Flags.OnTransitionMoveToEat);
        }
        else if (outputs[0] < 0.0f)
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

        // reset persistent eating fields
        isEating = false;
        eatTurnsRemaining = 0;
        eatenCount = 0;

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
    }

    public override void SetEatState(bool state)
    {
        // intentionally no-op; eating tracked with isEating/eatenCount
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
        eatBrain.inputs = eatInputs;
    }
}

// state classes updated to accept an optional askForTransition delegate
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
        Carnivore carn = parameters.Length > 6 ? parameters[6] as Carnivore : null;
        Action askForTransition = parameters.Length > 7 ? parameters[7] as Action : null;

        behaviour.AddMultitreadableBehaviours(0, () =>
        {
            // Initial contact: if carnivore starts the tick on the same cell as a herbivore, apply damage immediately.
            // This makes "starting a turn on the same cell" cause damage per spec.
            if (herb != null && position.x == nearHerbPos.x && position.y == nearHerbPos.y)
            {
                bool died = herb.ReceiveDamage();
                brain.fitnessReward += 10f;

                // If the herb died and is available to be eaten, request transition to eating.
                if (died && herb.CanBeEaten())
                {
                    askForTransition?.Invoke();
                }

                // After applying contact damage we skip movement for this tick.
                return;
            }

            int movementPerTurn = 0;
            if (outputs[0] > positiveHalf) movementPerTurn = 2;
            else if (outputs[0] > 0) movementPerTurn = 1;
            else movementPerTurn = 0;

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


                if ((newPos.x == minX && dir.x < 0) || (newPos.x == maxX && dir.x > 0) ||
                    (newPos.y == minY && dir.y < 0) || (newPos.y == maxY && dir.y > 0))
                {
                    brain.fitnessReward -= 1f;
                    break;
                }

                float distanceFromHerb = MKMath.GetLinearDistanceFrom(newPos, nearHerbPos);

                if (previousDistance == float.PositiveInfinity)
                    previousDistance = MKMath.GetLinearDistanceFrom(position, nearHerbPos);

                float delta = previousDistance - distanceFromHerb;

                brain.fitnessReward += delta * 5f;

                if (Math.Abs(delta) < 0.001f)
                    brain.fitnessReward -= 0.5f;

                int remainingDx = Math.Abs(nearHerbPos.x - newPos.x);
                int remainingDy = Math.Abs(nearHerbPos.y - newPos.y);
                if (remainingDx > 0 && dir.x == 0) brain.fitnessReward -= 0.5f;
                if (remainingDy > 0 && dir.y == 0) brain.fitnessReward -= 0.3f;

                if (newPos.x == nearHerbPos.x && newPos.y == nearHerbPos.y)
                {
                    bool died = herb.ReceiveDamage();
                    brain.fitnessReward += 10f;

                    if (herb != null && herb.CanBeEaten())
                    {
                        askForTransition?.Invoke();
                    }
                    break;
                }
                previousDistance = distanceFromHerb;

                onMove?.Invoke(dir);
            }

            brain.fitnessReward -= 0.25f;
        });
        return behaviour;
    }

    public override BehavioursActions GetOnExitBehaviour(params object[] parameters)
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
    public override BehavioursActions GetOnEnterBehaviour(params object[] parameters)
    {
        brain = parameters[0] as NeuralNetwork;
        sim = parameters.Length > 1 ? parameters[1] as Simulation : null;
        sim?.SetBrainActive(brain, true);
        return default;
    }
    public override BehavioursActions GetTickBehaviour(params object[] parameters)
    {
        BehavioursActions behaviour = new BehavioursActions();

        float[] outputs = parameters[0] as float[];
        Vector2 position = (Vector2)parameters[1];
        Vector2 nearFoodPos = (Vector2)parameters[2];
        Carnivore carn = parameters.Length > 3 ? parameters[3] as Carnivore : null;
        Herbivore herb = parameters.Length > 4 ? parameters[4] as Herbivore : null;
        Action askForTransition = parameters.Length > 5 ? parameters[5] as Action : null;

        behaviour.AddMultitreadableBehaviours(0, () =>
        {
            if (carn == null) return;
            Herbivore herbAtPos = sim?.GetHerbivoreByPosition(carn.position);

            // If already in an eating session, consume the turn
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
                    // ensure carcass remains available to scavengers after carnivore finishes
                    if (herbAtPos != null)
                        herbAtPos.canBeEatenByScav = true;
                    // finished eating -> ask whether to transition
                    askForTransition?.Invoke();
                }
                return;
            }

            // If not eating yet: if brain requests eat and there's a carcass (dead herb) at position, claim and start eating
            if (outputs != null && outputs.Length > 0 && outputs[0] > 0f && herbAtPos != null && herbAtPos.CanBeEaten())
            {
                bool claimed = false;
                lock (herbAtPos)
                {
                    if (herbAtPos.CanBeEaten())
                    {
                        // claim it so other carnivores won't try to eat the same herb
                        herbAtPos.canBeEatenByCarn = false;
                        // do not remove scavenger visibility here — carcass should remain visible to scavengers
                        claimed = true;
                    }
                }

                if (claimed)
                {
                    carn.isEating = true;
                    carn.eatTurnsRemaining = carn.maxEating;
                    // consume one turn immediately
                    carn.eatTurnsRemaining--;
                    brain.fitnessReward += 20f;
                    if (carn.eatTurnsRemaining <= 0)
                    {
                        carn.isEating = false;
                        carn.eatenCount++;
                        carn.hasEaten = true;
                        // finished eating immediately -> ask for transition
                        // ensure carcass remains available to scavengers
                        if (herbAtPos != null)
                            herbAtPos.canBeEatenByScav = true;
                        askForTransition?.Invoke();
                    }
                }
            }
        });
        return behaviour;
    }
    public override BehavioursActions GetOnExitBehaviour(params object[] parameters)
    {
        Simulation sim = parameters.Length > 1 ? parameters[1] as Simulation : null;
        sim?.SetBrainActive(brain, false);
        return default;
    }
}