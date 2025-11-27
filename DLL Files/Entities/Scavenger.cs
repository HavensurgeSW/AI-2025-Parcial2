using IA_Library_MK2.Entities;
using IA_Library_MK2.FSM;
using IA_Library_MK2.Grid;
using IA_Library_MK2.NN;
using MKUtil;
using System;
using System.Collections.Generic;
using System.Numerics;


namespace IA_Library_MK2.Entities
{
    public class Scavenger : AI_Agent
    {
        public NeuralNetwork flockingBrain;
        private Genome stateGenome;
        private Genome flockingGenome;

        float minEatRadius;
        public MKUtil.Vector2f dir = new MKUtil.Vector2f(1, 1);
        protected MKUtil.Vector2 nearFoodPos;
        protected Herbivore nearHerbivore;
        protected List<Scavenger> nearBoids = new List<Scavenger>();
        public float rotation = 0;
        public float speed = 25;
        protected float radius = 2;
        private float deltaTime = 0;
        bool hasEaten = false;

        public Vector2f worldPos;

        public Scavenger(Simulation sm, MKGrid g, NeuralNetwork mainBrain, NeuralNetwork flockingBrain) :
            base(sm,
                g, mainBrain)
        {
            this.flockingBrain = flockingBrain;

            minEatRadius = 4f;

            Action<MKUtil.Vector2f> setDir = MoveTo;
            Action<int> setEatingCounter;
            // pass flockingBrain.outputs as the first parameter so flocking controls turning (left/right)
            fsm.AddBehaviour<ScavMoveToEatState>(States.MoveToFood,
                onEnterParameters: () => { return new object[] { flockingBrain, worldPos, minEatRadius, flockingBrain }; },
                onTickParameters: () =>
                {
                    return new object[]
                    {
                        // use flocking outputs as the behaviour inputs (left/right + multipliers)
                        flockingBrain.outputs, worldPos, nearFoodPos, minEatRadius, hasEaten, nearHerbivore,
                        setDir, currentFood, setEatingCounter = b => currentFood = b, dir, rotation, speed,
                        radius, nearBoids, deltaTime, this
                    };
                });

            fsm.ForcedState(States.MoveToFood);
        }

        public override void Update(float deltaTime)
        {
            fsm.Tick();
            Move(deltaTime);
        }

        public override void Reset()
        {
           
            eaten = false;
            canRepoduce = false;
            currentFood = 0;

            worldPos = SM.RandomizePositionBetween(new MKUtil.Vector2(0, 0), new MKUtil.Vector2(grid.gridSize.x, grid.gridSize.y));
            position.x = (int)Math.Floor(worldPos.x);
            position.y = (int)Math.Floor(worldPos.y);

            dir = new MKUtil.Vector2f(1, 1);
            rotation = 0f;

            stateBrain?.ResetFitness();
            flockingBrain?.ResetFitness();

            nearBoids?.Clear();
            nearHerbivore = null;

            fsm.ForcedState(States.MoveToFood);
        }

        public override void ChooseNextState(float[] outputs)
        {
            throw new NotImplementedException();
        }

        public void MoveTo(Vector2f direction)
        {
            dir = direction;
        }

        public override void MoveTo(MKUtil.Vector2 direction)
        {
            throw new NotImplementedException();
        }

        public void Move(float deltaTime)
        {
            Vector2f dirf = dir;
            worldPos += dirf * speed * deltaTime;


            int maxX = Math.Max(1, grid.gridSize.x);
            int maxY = Math.Max(1, grid.gridSize.y);

            if (worldPos.x < 0f) worldPos.x = maxX - 1;
            else if (worldPos.x >= maxX) worldPos.x = 0;

            if (worldPos.y < 0f) worldPos.y = maxY - 1;
            else if (worldPos.y >= maxY) worldPos.y = 0;
        }

        public override void SettingBrainUpdate(float deltaTime)
        {
            this.deltaTime = deltaTime;
            nearFoodPos = GetNearestFoodPosition();

            // Guard stateBrain
            if (stateBrain != null)
            {

                MKUtil.Vector2f dirToFood = new MKUtil.Vector2f(nearFoodPos.x - position.x, nearFoodPos.y - position.y);
                if (dirToFood != MKUtil.Vector2f.Zero)
                    dirToFood = MKUtil.Vector2f.Normalize(dirToFood);

                MKUtil.Vector2f forward = dir;
                if (forward != MKUtil.Vector2f.Zero)
                    forward = MKUtil.Vector2f.Normalize(forward);

                stateBrain.inputs = new[] { dirToFood.x, dirToFood.y, forward.x, forward.y };
            }

            nearBoids = GetNearestAgents() ?? new List<Scavenger>();
            nearHerbivore = GetNearestFoodAgent();

            if (flockingBrain != null)
            {
                Scavenger n0 = (nearBoids.Count > 0 && nearBoids[0] != null) ? nearBoids[0] : this;
                Scavenger n1 = (nearBoids.Count > 1 && nearBoids[1] != null) ? nearBoids[1] : this;

                flockingBrain.inputs = new[]
                {
                    position.x, position.y,
                    n0.position.x, n0.position.y,
                    n1.position.x, n1.position.y,
                    n0.rotation, n1.rotation
                };
            }
        }

        public override MKUtil.Vector2 GetNearestFoodPosition()
        {

            return SM.GetNearestHerbivorePosition(position);
        }

        public Herbivore GetNearestFoodAgent()
        {
            return SM.GetHerbivoreByPosition(position);
        }

        private List<Scavenger> GetNearestAgents()
        {
            return SM.GetNearestScavengers(position, 3);
        }

        public override void SetEatState(bool state)
        {
            hasEaten = state;
        }

        public override void ApplyFitness()
        {
            flockingBrain.ApplyFitness();

            stateBrain.fitnessMultiplier = 0f;
            stateBrain.fitnessReward = 0f;
            stateBrain.fitnessReward += flockingBrain.fitnessReward + (hasEaten ? flockingBrain.fitnessReward : 0);
            stateBrain.fitnessMultiplier += flockingBrain.fitnessMultiplier + (hasEaten ? 1 : 0);

            stateBrain.ApplyFitness();
        }

        public override void SetBrain(Genome genome, NeuralNetwork brain)
        {
            // Match the incoming brain reference to either the state brain (inherited) or the flocking brain.
            // Store the genome and update the brain reference only if it's a different instance.
            if (brain == flockingBrain)
            {
                flockingGenome = genome;
                if (!ReferenceEquals(flockingBrain, brain))
                    flockingBrain = brain;
            }
            else if (brain == stateBrain)
            {
                stateGenome = genome;
                if (!ReferenceEquals(stateBrain, brain))
                    stateBrain = brain;
            }
        }
        public override void AskForTransition()
        {
            throw new NotImplementedException();
        }
    }
}

public class ScavMoveToEatState : State
{
    private float MinEatRadius;
    private int counter;
    private Vector2f dir;
    private float speed;
    private float radius;
    private NeuralNetwork flockingBrain;
    private NeuralNetwork brain;
    Vector2f Aligment;
    Vector2f Cohesion;
    Vector2f Separation;
    Vector2f position;
    float positiveHalf;
    float negativeHalf;

    // counter to track scavenger staying near a dead herb for reproduction eligibility
    private int nearDeadHerbCounter = 0;
    private const float DeadHerbRadius = 6f; // 6 tiles
    private const int RequiredTurnsNearDeadHerb = 30; // 30 turns

    public override BehavioursActions GetOnEnterBehaviour(params object[] parameters)
    {
        // now 'brain' will be the flocking brain (produces left/right + flocking multipliers)
        brain = parameters[0] as NeuralNetwork;
        position = (MKUtil.Vector2f)(parameters[1]);
        MinEatRadius = (float)(parameters[2]);
        positiveHalf = 0.5f;
        negativeHalf = -0.5f;
        flockingBrain = parameters[3] as NeuralNetwork;
        return default;
    }

    public override BehavioursActions GetTickBehaviour(params object[] parameters)
    {
        BehavioursActions behaviour = new BehavioursActions();

        // first parameter is now flockingBrain.outputs (turning + multipliers)
        float[] outputs = parameters[0] as float[];
        position = (MKUtil.Vector2f)(parameters[1]);
        MKUtil.Vector2 nearFoodPos = (MKUtil.Vector2)parameters[2];
        MinEatRadius = (float)(parameters[3]);
        bool hasEatenFood = (bool)parameters[4];
        Herbivore herbivore = parameters[5] as Herbivore;
        var onMove = parameters[6] as Action<Vector2f>;
        counter = (int)parameters[7];
        var onEat = parameters[8] as Action<int>;
        dir = (Vector2f)parameters[9];
        float rotation = (float)(parameters[10]);
        speed = (float)(parameters[11]);
        radius = (float)(parameters[12]);
        List<Scavenger> nearScavengers = parameters[13] as List<Scavenger>;
        float deltaTime = (float)parameters[14];

        // scavenger instance passed as last param (index 15 in the calling array)
        Scavenger scav = parameters.Length > 15 ? parameters[15] as Scavenger : null;

        behaviour.AddMultitreadableBehaviours(0, () =>
        {
            List<Vector2f> newPositions = new List<Vector2f> { nearFoodPos };
            float distanceFromFood = GetDistanceFrom(newPositions);

            if (distanceFromFood < MinEatRadius && !hasEatenFood)
            {
                counter++;
                onEat.Invoke(counter);
                brain.fitnessReward += 1;

                if (counter >= 20)
                {
                    brain.fitnessReward += 20;
                    brain.fitnessMultiplier += 0.10f;
                    hasEatenFood = true;
                }
            }
            else if (distanceFromFood > MinEatRadius)
            {
                brain.fitnessMultiplier -= 0.05f;
            }

            // ---- new: detect dead herbivore and toggle scavenger reproduction eligibility ----
            if (herbivore != null)
            {
                bool isDeadHerb = false;
                try
                {
                    // prefer existing API if available
                    isDeadHerb = (herbivore.lives <= 0) || herbivore.CanBeEaten();
                }
                catch
                {
                    isDeadHerb = (herbivore.lives <= 0);
                }

                if (isDeadHerb)
                {
                    // compute distance between scavenger position and herbivore position
                    var herbPos = new Vector2f(herbivore.position.x, herbivore.position.y);
                    float distToHerb = Vector2f.Distance(position, herbPos);

                    if (distToHerb <= DeadHerbRadius)
                    {
                        nearDeadHerbCounter++;
                        // when sustained for required turns, grant reproduction eligibility
                        if (nearDeadHerbCounter >= RequiredTurnsNearDeadHerb)
                        {
                            if (scav != null)
                                scav.canRepoduce = true;
                            brain.fitnessReward += 5f;
                        }
                    }
                    else
                    {
                        // left the area -> reset
                        if (nearDeadHerbCounter > 0) nearDeadHerbCounter = 0;
                        if (scav != null && scav.canRepoduce) scav.canRepoduce = false;
                    }
                }
                else
                {
                    // herb is not dead -> reset counter and flag
                    if (nearDeadHerbCounter > 0) nearDeadHerbCounter = 0;
                    if (scav != null && scav.canRepoduce) scav.canRepoduce = false;
                }
            }
            // -------------------------------------------------------------------------------

            // turning portion uses outputs[0..1] as before
            float leftValue = 0f;
            float rightValue = 0f;
            if (outputs != null && outputs.Length >= 2)
            {
                leftValue = outputs[0];
                rightValue = outputs[1];
            }

            float netRotationValue = leftValue - rightValue;
            float turnAngle = netRotationValue * ((float)Math.PI / 180f);

            var rotationMatrix = new Matrix3x2(
                (float)Math.Cos(turnAngle), (float)Math.Sin(turnAngle),
                (float)-Math.Sin(turnAngle), (float)Math.Cos(turnAngle),
                0f, 0f
            );

            dir = Vector2f.Transform(dir, rotationMatrix);
            dir = Vector2f.Normalize(dir);
            rotation += netRotationValue;

            rotation = (rotation + 360) % 360;
        });

        behaviour.AddMultitreadableBehaviours(1, () =>
        {
            // safety guards
            if (flockingBrain == null || flockingBrain.outputs == null)
                return;

            // Expect at least 6 outputs: [turnLeft, turnRight, alignMul, cohesionMul, separationMul, directionMul]
            if (flockingBrain.outputs.Length < 6)
                return;

            // Compute the canonical flocking vectors from neighbors
            if (nearScavengers == null || nearScavengers.Count == 0)
            {
                flockingBrain.fitnessMultiplier -= 0.02f;
                return;
            }

            // compute base vectors using existing helpers
            Vector2f alignmentCalc, cohesionCalc, separationCalc;
            try
            {
                alignmentCalc = AlignmentCalc(nearScavengers);
            }
            catch { alignmentCalc = Vector2f.Zero; }

            try
            {
                cohesionCalc = CohesionCalc(nearScavengers);
            }
            catch { cohesionCalc = Vector2f.Zero; }

            try
            {
                separationCalc = SeparationCalc(nearScavengers);
            }
            catch { separationCalc = Vector2f.Zero; }

            // ensure non-zero
            if (alignmentCalc != Vector2f.Zero) alignmentCalc = Vector2f.Normalize(alignmentCalc);
            if (cohesionCalc != Vector2f.Zero) cohesionCalc = Vector2f.Normalize(cohesionCalc);
            if (separationCalc != Vector2f.Zero) separationCalc = Vector2f.Normalize(separationCalc);
            Vector2f forward = dir;
            if (forward != Vector2f.Zero) forward = Vector2f.Normalize(forward);

            // Read multipliers from outputs (clamped to reasonable ranges)
            float alignMul = Clamp(flockingBrain.outputs[2], -5f, 5f);
            float cohesionMul = Clamp(flockingBrain.outputs[3], -5f, 5f);
            float separationMul = Clamp(flockingBrain.outputs[4], -5f, 5f);
            float directionMul = Clamp(flockingBrain.outputs[5], -5f, 5f);

            // Compose final flocking influence using multipliers as required by spec
            Vector2f flockingInfluence = Vector2f.Zero;
            flockingInfluence += alignmentCalc * alignMul;
            flockingInfluence += cohesionCalc * cohesionMul;
            flockingInfluence += separationCalc * separationMul;
            flockingInfluence += forward * directionMul;

            // If the composed vector is zero, fallback to forward to avoid NaNs
            Vector2f finalDirection = flockingInfluence;
            if (finalDirection == Vector2f.Zero)
                finalDirection = forward != Vector2f.Zero ? forward : new Vector2f(1, 0);
            else
                finalDirection = Vector2f.Normalize(finalDirection);

            onMove.Invoke(finalDirection);
            position += finalDirection * speed * deltaTime;

            // Evaluate flockingBrain output usefulness by alignment with canonical vectors
            const float eps = 0.1f;

            try
            {
                // Alignment alignment
                if (alignmentCalc != Vector2f.Zero)
                {
                    float alignScore = finalDirection.x * alignmentCalc.x + finalDirection.y * alignmentCalc.y;
                    if (alignScore > 0.5f) flockingBrain.fitnessReward += 1.5f;
                    else flockingBrain.fitnessMultiplier -= 0.02f;
                }

                // Cohesion alignment
                if (cohesionCalc != Vector2f.Zero)
                {
                    float cohesionScore = finalDirection.x * cohesionCalc.x + finalDirection.y * cohesionCalc.y;
                    if (cohesionScore > 0.5f) flockingBrain.fitnessReward += 1.0f;
                    else flockingBrain.fitnessMultiplier -= 0.02f;
                }

                // Separation alignment (we expect finalDirection to have some component opposite to neighbors if separation is strong)
                if (separationCalc != Vector2f.Zero)
                {
                    float separationScore = finalDirection.x * separationCalc.x + finalDirection.y * separationCalc.y;
                    if (separationScore > 0.3f) flockingBrain.fitnessReward += 0.8f;
                    else flockingBrain.fitnessMultiplier -= 0.02f;
                }
            }
            catch
            {
                flockingBrain.fitnessMultiplier -= 0.05f;
            }
        });

        return behaviour;
    }

    public override BehavioursActions GetOnExitBehaviour(params object[] parameters)
    {
        //brain.ApplyFitness();
        //flockingBrain.ApplyFitness();
        return default;
    }

    public Vector2f AlignmentCalc(List<Scavenger> scavengers)
    {

        Vector2f avg = Vector2f.Zero;
        foreach (Scavenger b in scavengers)
        {
            avg += b.dir * b.speed;
        }
        avg /= scavengers.Count;
        avg = Vector2f.Normalize(avg);
        return avg;
    }

    public Vector2f CohesionCalc(List<Scavenger> scavengers)
    {

        Vector2f avg = Vector2f.Zero;
        foreach (Scavenger b in scavengers)
        {
            avg += b.position;
        }
        avg /= scavengers.Count;
        avg = (avg - position);
        avg = Vector2f.Normalize(avg);
        return avg;
    }

    public Vector2f SeparationCalc(List<Scavenger> scavengers)
    {
        Vector2f avg = Vector2f.Zero;
        foreach (Scavenger b in scavengers)
        {
            avg += (b.position - position);
        }
        avg /= scavengers.Count;
        avg *= -1;
        avg = Vector2f.Normalize(avg);
        return avg;
    }
    protected float GetDistanceFrom(List<Vector2f> enemies)
    {
        float distance = float.MaxValue;
        foreach (var enemy in enemies)
        {
            float newDistance = Vector2f.Distance(position, enemy);
            if (distance > newDistance)
            {
                distance = newDistance;
            }
        }

        return distance;
    }

    // Helper because Math.Clamp may not be available on this target/framework
    private static float Clamp(float value, float min, float max)
    {
        if (value < min) return min;
        if (value > max) return max;
        return value;
    }
}