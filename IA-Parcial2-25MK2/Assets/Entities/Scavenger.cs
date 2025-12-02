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
            this.stateBrain = mainBrain;

            minEatRadius = 4f;

            Action<MKUtil.Vector2f> setDir = MoveTo;
            Action<int> setEatingCounter;

            // Added Simulation reference to onEnter parameters to allow activation/deactivation
            fsm.AddBehaviour<ScavMoveToEatState>(States.MoveToFood,
                onEnterParameters: () => { return new object[] { stateBrain, SM, worldPos, minEatRadius, flockingBrain }; },
                onTickParameters: () =>
                {
                    return new object[]
                    {
                        flockingBrain.outputs, worldPos, nearFoodPos, minEatRadius, hasEaten, nearHerbivore,
                        setDir, currentFood, setEatingCounter = b => currentFood = b, dir, rotation, speed,
                        radius, nearBoids, deltaTime, this
                    };
                },
                onExitParameters: () => { return new object[] { stateBrain, SM, flockingBrain }; });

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
            hasEaten = false;

            fsm.ForcedState(States.MoveToFood);
        }

        public override void ChooseNextState(float[] outputs)
        {
            // Single state currently – no transitions required
        }

        public void MoveTo(Vector2f direction)
        {
            dir = direction;
        }

        public override void MoveTo(MKUtil.Vector2 direction)
        {
            // Not used for scavengers (continuous movement)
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

            position.x = (int)Math.Floor(worldPos.x);
            position.y = (int)Math.Floor(worldPos.y);
        }

        public override void SettingBrainUpdate(float deltaTime)
        {
            this.deltaTime = deltaTime;
            nearFoodPos = SM.GetNearestCarcass(position);

            if (stateBrain != null)
            {
                MKUtil.Vector2f dirToFood = new MKUtil.Vector2f(nearFoodPos.x - position.x, nearFoodPos.y - position.y);
                if (dirToFood != MKUtil.Vector2f.Zero)
                    dirToFood = MKUtil.Vector2f.Normalize(dirToFood);

                MKUtil.Vector2f forward = dir;
                if (forward != MKUtil.Vector2f.Zero)
                    forward = MKUtil.Vector2f.Normalize(forward);

                // Inputs: vector to carcass + current forward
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
            // Use carcass positions instead of live herbivores
            return SM.GetNearestCarcass(position);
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
            // No multi-state transitions for scavenger yet
        }
    }

    public class ScavMoveToEatState : State
    {
        NeuralNetwork stateBrain;
        NeuralNetwork flockingBrain;
        Simulation sim;

        // Counters for proximity & carcass lifecycle
        int proximityTurns;
        int carcassPresenceTurns;

        // Cached radius for eating logic
        float eatRadius;

        public override BehavioursActions GetOnEnterBehaviour(params object[] parameters)
        {
            stateBrain = parameters[0] as NeuralNetwork;
            sim = parameters[1] as Simulation;
            Vector2f worldPos = (Vector2f)parameters[2]; // not used directly, kept for symmetry
            eatRadius = (float)parameters[3];
            flockingBrain = parameters[4] as NeuralNetwork;

            proximityTurns = 0;
            carcassPresenceTurns = 0;

            sim?.SetBrainActive(stateBrain, true);
            sim?.SetBrainActive(flockingBrain, true);

            return default;
        }

        public override BehavioursActions GetOnExitBehaviour(params object[] parameters)
        {
            NeuralNetwork sb = parameters[0] as NeuralNetwork;
            Simulation s = parameters[1] as Simulation;
            NeuralNetwork fb = parameters[2] as NeuralNetwork;
            s?.SetBrainActive(sb, false);
            s?.SetBrainActive(fb, false);
            return default;
        }

        public override BehavioursActions GetTickBehaviour(params object[] parameters)
        {
            // Parameters:
            // 0 outputs (flocking brain), 1 worldPos, 2 nearFoodPos, 3 minEatRadius, 4 hasEaten,
            // 5 nearHerbivore, 6 setDir, 7 currentFood, 8 setEatingCounter, 9 dir, 10 rotation,
            // 11 speed, 12 radius, 13 nearBoids, 14 deltaTime, 15 self
            float[] outputs = parameters[0] as float[];
            Vector2f worldPos = (Vector2f)parameters[1];
            MKUtil.Vector2 nearFoodPos = (MKUtil.Vector2)parameters[2];
            float minEatRadius = (float)parameters[3];
            bool hasEaten = (bool)parameters[4];
            Herbivore nearHerb = parameters[5] as Herbivore; // could be null
            var setDir = parameters[6] as Action<Vector2f>;
            int currentFood = (int)parameters[7];
            var setEatingCounter = parameters[8] as Action<int>;
            Vector2f currentDir = (Vector2f)parameters[9];
            float rotation = (float)parameters[10];
            float speed = (float)parameters[11];
            float boidRadius = (float)parameters[12];
            List<Scavenger> neighbors = parameters[13] as List<Scavenger>;
            float deltaTime = (float)parameters[14];
            Scavenger self = parameters[15] as Scavenger;

            BehavioursActions behaviour = new BehavioursActions();
            behaviour.AddMultitreadableBehaviours(0, () =>
            {

                Vector2f forward = currentDir;
                if (forward != Vector2f.Zero) forward = Vector2f.Normalize(forward);
                Vector2f alignment = Vector2f.Zero;
                Vector2f cohesion = Vector2f.Zero;
                Vector2f separation = Vector2f.Zero;

                // Separation tuning
                float minSep = Math.Max(boidRadius * 2.0f, 1f);     // desired gap between agents
                float hardSep = Math.Max(boidRadius * 1.1f, 0.5f);   // very close => strong push
                float minSepSq = minSep * minSep;
                float hardSepSq = hardSep * hardSep;

                int nCount = 0;
                float nearestSq = float.MaxValue;
                Vector2f nearestDiff = Vector2f.Zero;

                for (int i = 0; i < neighbors.Count; i++)
                {
                    var n = neighbors[i];
                    if (n == null || ReferenceEquals(n, self)) continue;
                    nCount++;

                    Vector2f nForward = n.dir;
                    if (nForward != Vector2f.Zero) nForward = Vector2f.Normalize(nForward);
                    alignment += nForward;
                    cohesion += n.worldPos;

                    Vector2f diff = worldPos - n.worldPos;
                    float distSq = diff.x * diff.x + diff.y * diff.y;

                    if (distSq < nearestSq)
                    {
                        nearestSq = distSq;
                        nearestDiff = diff;
                    }

                    // Repel when inside the preferred gap
                    if (distSq > 1e-4f && distSq < minSepSq)
                    {
                        separation += diff / distSq; // stronger the closer it gets
                    }
                }

                if (nCount > 0)
                {
                    alignment /= nCount;
                    if (alignment != Vector2f.Zero) alignment = Vector2f.Normalize(alignment);

                    cohesion /= nCount;
                    cohesion -= worldPos;
                    if (cohesion != Vector2f.Zero) cohesion = Vector2f.Normalize(cohesion);

                    if (separation != Vector2f.Zero) separation = Vector2f.Normalize(separation);
                }

                // Compute neighbour centroid as default cohesion target
                Vector2f cohVec = Vector2f.Zero;
                if (nCount > 0)
                {
                    Vector2f centroid = cohesion / nCount;   // cohesion currently stores sum(worldPos)
                    cohVec = centroid - worldPos;            // vector toward centroid
                    if (cohVec != Vector2f.Zero) cohVec = Vector2f.Normalize(cohVec);
                }

                // If a carcass is available, override cohesion to point to it
                // Simulation.GetNearestCarcass() returns 'position' when none exists (safeguard).
                // Use that to detect availability.
                bool carcassAvailable = !(nearFoodPos.x == self.position.x && nearFoodPos.y == self.position.y);
                if (carcassAvailable)
                {
                    Vector2f carcassDir = new Vector2f(nearFoodPos.x - worldPos.x, nearFoodPos.y - worldPos.y);
                    if (carcassDir != Vector2f.Zero) cohVec = Vector2f.Normalize(carcassDir);
                }

                float wAlign = outputs.Length > 0 ? outputs[0] : 0f;
                float wCoh   = outputs.Length > 1 ? outputs[1] : 0f;
                float wSep   = outputs.Length > 2 ? outputs[2] : 0f;
                float wFwd   = outputs.Length > 3 ? outputs[3] : 1f;

                // Base flocking steer: use cohVec instead of previous 'cohesion' normalization
                Vector2f steer = alignment * wAlign
                               + cohVec    * wCoh
                               + separation * (0.75f + Math.Max(0f, wSep))
                               + forward   * wFwd;

                // Strong, non-negotiable push when too close
                if (nearestSq < hardSepSq && nearestDiff != Vector2f.Zero)
                {
                    steer += Vector2f.Normalize(nearestDiff) * 2.0f;   // strong push
                }
                else if (nearestSq < minSepSq && nearestDiff != Vector2f.Zero)
                {
                    steer += Vector2f.Normalize(nearestDiff) * 0.5f;   // gentle push
                }

                // Continuous turn using a single 0..1 output:
                //  - 0.5 = straight
                //  - (0.5,1] = turn right strength
                //  - [0,0.5) = turn left strength
                if (outputs.Length > 4 && forward != Vector2f.Zero)
                {
                    float turn01 = Math.Clamp(outputs[4], 0f, 1f); // NN output in [0..1]
                    float rightAmt = Math.Max(0f, (turn01 - 0.5f) * 2f); // 0..1
                    float leftAmt  = Math.Max(0f, (0.5f - turn01) * 2f); // 0..1

                    // Small deadzone to reduce micro-oscillation near straight
                    const float deadZone = 0.05f;
                    if (rightAmt < deadZone) rightAmt = 0f; else rightAmt = (rightAmt - deadZone) / (1f - deadZone);
                    if (leftAmt  < deadZone) leftAmt  = 0f; else leftAmt  = (leftAmt  - deadZone) / (1f - deadZone);

                    // Optional gain to tame turning intensity
                    const float turnGain = 0.75f;

                    Vector2f left  = new Vector2f(-forward.y,  forward.x);
                    Vector2f right = new Vector2f( forward.y, -forward.x);

                    steer += right * (rightAmt * turnGain);
                    steer += left  * (leftAmt  * turnGain);
                }
                if (steer != Vector2f.Zero)
                    steer = Vector2f.Normalize(steer);

                // Ensure continuous movement
                if (steer == Vector2f.Zero)
                    steer = forward == Vector2f.Zero ? new Vector2f(1, 0) : forward;

                setDir?.Invoke(steer);

                // ----------------------------
                // Carcass proximity & eating logic
                // ----------------------------
                float dx = (worldPos.x - nearFoodPos.x);
                float dy = (worldPos.y - nearFoodPos.y);
                float distance = (float)Math.Sqrt(dx * dx + dy * dy);

                // Within radius counts toward proximity
                if (distance <= minEatRadius)
                {
                    proximityTurns++;
                    carcassPresenceTurns++;

                    // Reward staying near carcass to learn approach
                    stateBrain.fitnessMultiplier += 0.05f;
                    stateBrain.fitnessReward += 1f;

                    // After 20 turns near carcass allow eating (once per carcass)
                    if (proximityTurns >= 20 && self.currentFood < self.maxFood)
                    {
                        UnityEngine.Debug.Log($"Scavenger at {self.position.x},{self.position.y} eating carcass at {nearFoodPos.x},{nearFoodPos.y}");
                        currentFood++;
                        setEatingCounter?.Invoke(currentFood);
                        // do not permanently block further eating
                        self.SetEatState(currentFood >= self.maxFood);
                        self.canRepoduce = true;
                        stateBrain.fitnessReward += 50f;
                        stateBrain.fitnessMultiplier += 0.25f;
                        proximityTurns = 0;
                    }

                    if (carcassPresenceTurns >= 30)
                    {
                       
                        stateBrain.fitnessReward += 10f;
                        carcassPresenceTurns = 0;
                    }
                }
                else
                {
                    // Leaving radius resets proximity build-up (but not carcass presence counter)
                    if (proximityTurns > 0)
                        stateBrain.fitnessMultiplier -= 0.05f;
                    proximityTurns = 0;

                   // if you prefer the hasEaten gate, reset it once the agent leaves the carcass zone
                   if (hasEaten && self.currentFood < self.maxFood)
                       self.SetEatState(false);
                }

                // ----------------------------
                // Overlap avoidance reward / penalty
                // ----------------------------
                float closeSq = boidRadius * boidRadius * 0.25f; // actual overlap
                bool tooClose = nearestSq < closeSq;
                bool crowded  = nearestSq < minSepSq;

                if (tooClose)
                {
                    flockingBrain.fitnessMultiplier -= 0.20f;
                    flockingBrain.fitnessReward     -= 5f;
                }
                else if (crowded)
                {
                    flockingBrain.fitnessMultiplier -= 0.05f;
                    flockingBrain.fitnessReward     -= 1f;
                }
                else
                {
                    flockingBrain.fitnessReward     += 2f;
                    flockingBrain.fitnessMultiplier += 0.02f;
                }

                self.rotation = (float)Math.Atan2(steer.y, steer.x);
            });

            return behaviour;
        }
    }
}

