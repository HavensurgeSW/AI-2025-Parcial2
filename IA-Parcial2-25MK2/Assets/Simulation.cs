using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using IA_Library_MK2.ECS;
using IA_Library_MK2.Entities;
using IA_Library_MK2.Grid;
using IA_Library_MK2.NN;
using MKUtil;

namespace IA_Library_MK2
{
    public class Simulation
    {
        public MKGrid grid;
        GeneticAlgorithm GenAl =  new GeneticAlgorithm(6, 0.1f, 0.5f);
        int maxHerbivores = 40;
        int maxCarnCount = 20;
        int maxScavengers = 10;
        int maxPlants;


        int maxTurnsPerGen = 50;
        public int currentGeneration = 1;
        public int currentTurn = 0;

        int totalHerbivores;
        int totalCarnivores;

        public float averageHerbFitness = 0f;
        public float averageCarnFitness = 0f;

        private Dictionary<uint, NeuralNetwork> entities = new Dictionary<uint, NeuralNetwork>();

        // Freeze herbivore movement support
        private readonly int herbivoreFreezeGenerations = 10; // freeze duration
        private int herbivoreMovementFreezeUntilGen;          
        public bool IsHerbivoreMovementFrozen
        {
            get { return currentGeneration <= herbivoreMovementFreezeUntilGen; }
        }
        // Toggle: when true, epoch whole agents (compound genomes). When false, epoch per-brain lists.
        public bool EpochPerEntity { get; set; } = true;
        //Herbivore stuff
        List<BrainModel> herbModel = new List<BrainModel>();
        public List<Herbivore> herbivores = new List<Herbivore>();
        List<NeuralNetwork> herbStateBrain = new List<NeuralNetwork>();
        List<NeuralNetwork> herbMoveBrain = new List<NeuralNetwork>();
        List<NeuralNetwork> herbEatBrain = new List<NeuralNetwork>();
        List<NeuralNetwork> herbEscapeBrain = new List<NeuralNetwork>();

        NeuralData herbStateBrainData;
        NeuralData herbMoveBrainData;
        NeuralData herbEatBrainData;
        NeuralData herbEscapeBrainData;
        int survivingHerbs;
        int carnivoreKills; // ADDED

        //Carnivore stuff
        List<BrainModel> carnModel = new List<BrainModel>();
        public List<Carnivore> carnivores = new List<Carnivore>();
        List<NeuralNetwork> carnStateBrain = new List<NeuralNetwork>();
        List<NeuralNetwork> carnMoveBrain = new List<NeuralNetwork>();
        List<NeuralNetwork> carnEatBrain = new List<NeuralNetwork>();

        NeuralData carnStateBrainData;
        NeuralData carnMoveBrainData;
        NeuralData carnEatBrainData;

        // new: scavenger support
        List<BrainModel> scavModel = null;
        public List<Scavenger> scavengers = new List<Scavenger>();
        List<NeuralNetwork> scavStateBrain = new List<NeuralNetwork>();
        List<NeuralNetwork> scavFlockBrain = new List<NeuralNetwork>();
        NeuralData scavStateBrainData;
        NeuralData scavFlockBrainData;

        //Epoch stuff
        List<NeuralData> epochData = new List<NeuralData>();
        private System.Random random = new System.Random();

        public Simulation(MKGrid grid, int maxTurns, List<BrainModel> herbModels, List<BrainModel> carnModels = null,
            List < BrainModel > scavModels = null)
        {
            this.grid = grid;
            maxTurnsPerGen = maxTurns;
            this.herbModel = herbModels;
            this.carnModel = carnModels;
            this.scavModel = scavModels;

            // compute freeze window starting at currentGeneration (inclusive)
            herbivoreMovementFreezeUntilGen = currentGeneration + Math.Max(0, herbivoreFreezeGenerations) - 1;

            if (herbModel != null && herbModel.Count >= 4)
            {
                herbStateBrainData = new NeuralData
                {
                    brainStructure = herbModel[0].CreateBrain()
                };
                herbMoveBrainData = new NeuralData
                {
                    brainStructure = herbModel[1].CreateBrain()
                };
                herbEatBrainData = new NeuralData
                {
                    brainStructure = herbModel[2].CreateBrain()
                };
                herbEscapeBrainData = new NeuralData
                {
                    brainStructure = herbModel[3].CreateBrain()
                };

                epochData.Add(herbStateBrainData);
                epochData.Add(herbMoveBrainData);
                epochData.Add(herbEatBrainData);
                epochData.Add(herbEscapeBrainData);
            }
            else
            {
                herbStateBrainData = new NeuralData();
                herbMoveBrainData = new NeuralData();
                epochData.Add(herbStateBrainData);
                epochData.Add(herbMoveBrainData);
            }

            if (carnModel != null && carnModel.Count >= 3) { 
                carnStateBrainData = new NeuralData
                {
                    brainStructure = carnModel[0].CreateBrain()
                };
                carnMoveBrainData = new NeuralData
                {
                    brainStructure = carnModel[1].CreateBrain()
                };
                carnEatBrainData = new NeuralData
                {
                    brainStructure = carnModel[2].CreateBrain()
                };
                epochData.Add(carnStateBrainData);
                epochData.Add(carnMoveBrainData);
                epochData.Add(carnEatBrainData);

            }

            if (scavModel != null && scavModel.Count >= 2)
            {
                scavStateBrainData = new NeuralData
                {
                    brainStructure = scavModel[0].CreateBrain()
                };
                scavFlockBrainData = new NeuralData
                {
                    brainStructure = scavModel[1].CreateBrain()
                };
                epochData.Add(scavStateBrainData);
                epochData.Add(scavFlockBrainData);
            }

            ECSManager.Init();
            CreateEntities();
            CreateECSEntities();
        }
        public void UpdateSimulation(float deltaTime)
        {
            if (currentTurn < maxTurnsPerGen)
            {
                SettingBrain(deltaTime);
                UpdateInputs();
                ECSManager.Tick(deltaTime);
                UpdateOutputs(deltaTime);
                //UnityEngine.Debug.Log(herbivores[0].debugInfo);
                currentTurn++;
            }
            else
            {
                Epoch();
                NewGeneration();
            }
        }

        private void Epoch()
        {
            foreach (NeuralData DNA in epochData) {
                if (DNA != null)
                    DNA.generationCount = currentGeneration;
            }

            if (EpochPerEntity)
            {
                EpochSpeciesAgentsHerbivores();
                EpochSpeciesAgentsCarnivores();
                EpochSpeciesAgentsScavengers();
            }
            else
            {
                EpochHerbivores();
                EpochCarnivores();
                EpochScavengers();
            }
        }

        private void EpochSpeciesAgentsHerbivores()
        {
            if (herbivores == null || herbivores.Count == 0) return;

            List<AgentGenome> agents = new List<AgentGenome>(herbivores.Count);
            List<int> survivorIndices = new List<int>();
            float totalFitness = 0f;

            for (int i = 0; i < herbivores.Count; i++)
            {
                Herbivore h = herbivores[i];
                h.ApplyFitness();
                
                float f =
                    (h.stateBrain?.fitness ?? 0f) +
                    (h.moveFoodBrain?.fitness ?? 0f) +
                    (h.eatBrain?.fitness ?? 0f) +
                    (h.moveToEscapeBrain?.fitness ?? 0f);

                // Make eating overwhelmingly decisive
                if (h.hasEaten)
                    f += 1000f; // was 50f
                if (h.lives > 0)
                    f += 25f;   // keep survival modest

                totalFitness += f;

                var flat = AgentGenome.ConcatWeights(h.stateBrain, h.moveFoodBrain, h.eatBrain, h.moveToEscapeBrain);
                var ag = new AgentGenome(AgentGenome.Species.Herbivore, i, flat);
                ag.Segments.AddRange(AgentGenome.DescribeSegments(h.stateBrain, h.moveFoodBrain, h.eatBrain, h.moveToEscapeBrain));
                ag.Fitness = f;
                ag.Compound.fitness = f;
                agents.Add(ag);

                if (h.hasEaten || h.lives > 0)
                    survivorIndices.Add(i);
                else
                {
                    // reset per-brain fitness to avoid bias next epoch
                    h.stateBrain.fitness = h.stateBrain.fitnessReward = 0f; h.stateBrain.fitnessMultiplier = 1f;
                    h.moveFoodBrain.fitness = h.moveFoodBrain.fitnessReward = 0f; h.moveFoodBrain.fitnessMultiplier = 1f;
                    h.eatBrain.fitness = h.eatBrain.fitnessReward = 0f; h.eatBrain.fitnessMultiplier = 1f;
                    h.moveToEscapeBrain.fitness = h.moveToEscapeBrain.fitnessReward = 0f; h.moveToEscapeBrain.fitnessMultiplier = 1f;
                }
            }

            survivingHerbs = survivorIndices.Count;
            averageHerbFitness = herbivores.Count < 1 ? 0f : totalFitness / herbivores.Count;

            bool extinct = (survivorIndices.Count <= 1);

            // Choose GA params from NeuralData baseline (use state brain data as anchor)
            var nd = herbStateBrainData;
            int elite = nd != null ? nd.eliteCount : 6;
            float mutChance = nd != null ? nd.mutationChance : 0.1f;
            float mutRate = nd != null ? nd.mutationRate : 0.5f;
            if (extinct)
            {
                mutChance = Math.Min(1f, mutChance * 2f + 0.1f);
                mutRate = Math.Min(1f, mutRate * 2f + 0.1f);
            }

            var ga = new GeneticAlgorithm(elite, mutChance, mutRate);

            // Survivor subset selection: if not extinct and >1, restrict to survivors
            Genome[] parentGenomes;
            if (!extinct && survivorIndices.Count > 1)
            {
                parentGenomes = new Genome[survivorIndices.Count];
                for (int j = 0; j < survivorIndices.Count; j++)
                    parentGenomes[j] = agents[survivorIndices[j]].Compound;
            }
            else
            {
                parentGenomes = agents.Select(a => a.Compound).ToArray();
            }

            var offspringSubset = ga.Epoch(parentGenomes);

            // Expand offspring to full population by cycling over subset
            var expanded = new Genome[agents.Count];
            int k = 0;
            for (int i = 0; i < expanded.Length; i++)
            {
                expanded[i] = offspringSubset[k];
                k = (k + 1) % offspringSubset.Length;
            }

            // Apply atomically to all brains of each agent
            for (int i = 0; i < agents.Count; i++)
            {
                agents[i].Compound = expanded[i];
                agents[i].ApplyToBrains();

                // Wire Genome references back to agent per brain for traceability
                var h = herbivores[i];
                if (herbStateBrainData != null) herbStateBrainData.lastGenome = expanded;
                if (herbMoveBrainData != null) herbMoveBrainData.lastGenome = expanded;
                if (herbEatBrainData != null) herbEatBrainData.lastGenome = expanded;
                if (herbEscapeBrainData != null) herbEscapeBrainData.lastGenome = expanded;

  
                h.SetBrain(expanded[i], h.stateBrain);
                h.SetBrain(expanded[i], h.moveFoodBrain);
                h.SetBrain(expanded[i], h.eatBrain);
                h.SetBrain(expanded[i], h.moveToEscapeBrain);
            }

            foreach (var e in entities)
            {
                ECSManager.GetComponent<InputLayerComponent>(e.Key).layer = e.Value.GetInputLayer();
                ECSManager.GetComponent<HiddenLayerComponent>(e.Key).hiddenLayers = e.Value.GetHiddenLayers();
                ECSManager.GetComponent<OutputLayerComponent>(e.Key).layer = e.Value.GetOutputLayer();
            }
        }

        private void EpochSpeciesAgentsCarnivores()
        {
            if (carnivores == null || carnivores.Count == 0) return;

            var agents = new List<AgentGenome>(carnivores.Count);
            int survivorCount = 0;
            float totalFitness = 0f;

            for (int i = 0; i < carnivores.Count; i++)
            {
                var c = carnivores[i];
                c.ApplyFitness();

                float f =
                    (c.stateBrain?.fitness ?? 0f) +
                    (c.moveBrain?.fitness ?? 0f) +
                    (c.eatBrain?.fitness ?? 0f);

                // Bonuses: kills and eatenCount
                f += c.killsCount * 40f;
                f += c.eatenCount * 60f;
                if (c.hasEaten || c.eatenCount > 0) survivorCount++;

                totalFitness += f;

                var flat = AgentGenome.ConcatWeights(c.stateBrain, c.moveBrain, c.eatBrain);
                var ag = new AgentGenome(AgentGenome.Species.Carnivore, i, flat);
                ag.Segments.AddRange(AgentGenome.DescribeSegments(c.stateBrain, c.moveBrain, c.eatBrain));
                ag.Fitness = f;
                ag.Compound.fitness = f;
                agents.Add(ag);

                if (!(c.hasEaten || c.eatenCount > 0))
                {
                    c.moveBrain.fitness = c.moveBrain.fitnessReward = 0f; c.moveBrain.fitnessMultiplier = 1f;
                    c.eatBrain.fitness = c.eatBrain.fitnessReward = 0f; c.eatBrain.fitnessMultiplier = 1f;
                    c.stateBrain.fitness = c.stateBrain.fitnessReward = 0f; c.stateBrain.fitnessMultiplier = 1f;
                }
            }

            averageCarnFitness = carnivores.Count == 0 ? 0f : totalFitness / carnivores.Count;
            bool extinct = (survivorCount <= 1);

            var nd = carnStateBrainData;
            int elite = nd != null ? nd.eliteCount : 6;
            float mutChance = nd != null ? nd.mutationChance : 0.1f;
            float mutRate = nd != null ? nd.mutationRate : 0.5f;
            if (extinct)
            {
                SaveContigencyData(currentGeneration);
                mutChance = Math.Min(1f, mutChance * 2f + 0.1f);
                mutRate = Math.Min(1f, mutRate * 2f + 0.1f);
            }

            var ga = new GeneticAlgorithm(elite, mutChance, mutRate);
            var parents = agents.Select(a => a.Compound).ToArray();
            var offspring = ga.Epoch(parents);

            for (int i = 0; i < agents.Count && i < offspring.Length; i++)
            {
                agents[i].Compound = offspring[i];
                agents[i].ApplyToBrains();

                if (carnStateBrainData != null) carnStateBrainData.lastGenome = offspring;
                if (carnMoveBrainData != null) carnMoveBrainData.lastGenome = offspring;
                if (carnEatBrainData != null) carnEatBrainData.lastGenome = offspring;

                var c = carnivores[i];
                c.SetBrain(offspring[i], c.stateBrain);
                c.SetBrain(offspring[i], c.moveBrain);
                c.SetBrain(offspring[i], c.eatBrain);
            }

            foreach (var e in entities)
            {
                ECSManager.GetComponent<InputLayerComponent>(e.Key).layer = e.Value.GetInputLayer();
                ECSManager.GetComponent<HiddenLayerComponent>(e.Key).hiddenLayers = e.Value.GetHiddenLayers();
                ECSManager.GetComponent<OutputLayerComponent>(e.Key).layer = e.Value.GetOutputLayer();
            }
        }

        private void EpochSpeciesAgentsScavengers()
        {
            if (scavengers == null || scavengers.Count == 0) return;

            var agents = new List<AgentGenome>(scavengers.Count);
            float totalFitness = 0f;

            for (int i = 0; i < scavengers.Count; i++)
            {
                var s = scavengers[i];
                s.ApplyFitness();

                float f =
                    (s.stateBrain?.fitness ?? 0f) +
                    (s.flockingBrain?.fitness ?? 0f);

                totalFitness += f;

                var flat = AgentGenome.ConcatWeights(s.stateBrain, s.flockingBrain);
                var ag = new AgentGenome(AgentGenome.Species.Scavenger, i, flat);
                ag.Segments.AddRange(AgentGenome.DescribeSegments(s.stateBrain, s.flockingBrain));
                ag.Fitness = f;
                ag.Compound.fitness = f;
                agents.Add(ag);
            }

            var nd = scavStateBrainData ?? scavFlockBrainData;
            int elite = nd != null ? nd.eliteCount : 6;
            float mutChance = nd != null ? nd.mutationChance : 0.1f;
            float mutRate = nd != null ? nd.mutationRate : 0.5f;

            var ga = new GeneticAlgorithm(elite, mutChance, mutRate);
            var parents = agents.Select(a => a.Compound).ToArray();
            var offspring = ga.Epoch(parents);

            for (int i = 0; i < agents.Count && i < offspring.Length; i++)
            {
                agents[i].Compound = offspring[i];
                agents[i].ApplyToBrains();

                if (scavStateBrainData != null) scavStateBrainData.lastGenome = offspring;
                if (scavFlockBrainData != null) scavFlockBrainData.lastGenome = offspring;

                var s = scavengers[i];
                s.SetBrain(offspring[i], s.stateBrain);
                s.SetBrain(offspring[i], s.flockingBrain);
            }

            foreach (var e in entities)
            {
                ECSManager.GetComponent<InputLayerComponent>(e.Key).layer = e.Value.GetInputLayer();
                ECSManager.GetComponent<HiddenLayerComponent>(e.Key).hiddenLayers = e.Value.GetHiddenLayers();
                ECSManager.GetComponent<OutputLayerComponent>(e.Key).layer = e.Value.GetOutputLayer();
            }
        }

        void NewGeneration()
        {
            int finishedGeneration = currentGeneration;

            if (finishedGeneration % 500 == 0)
            {
                SaveSimulationData(finishedGeneration);
            }

            currentGeneration++;
            currentTurn = 0;

            RecreatePlants();

            int worldWidth = Math.Max(1, (int)(grid.gridSize.x * grid.cellSize));
            int worldHeight = Math.Max(1, (int)(grid.gridSize.y * grid.cellSize));


            int bottomMaxY = Math.Max(0, (int)(worldHeight / 4f) - 1);
            for (int i = 0; i < herbivores.Count; i++)
            {
                Herbivore herb = herbivores[i];
                herb.Reset(); // reset first
                var spawn = RandomizePositionBetween(new MKUtil.Vector2(0, 0), new MKUtil.Vector2(worldWidth - 1, bottomMaxY));
                herb.position.x = spawn.x;
                herb.position.y = spawn.y;
            }


            int topMinY = Math.Max(0, (int)((worldHeight * 3f) / 4f));
            for (int i = 0; i < carnivores.Count; i++)
            {
                Carnivore carn = carnivores[i];
                carn.Reset(); // reset first
                var spawn = RandomizePositionBetween(new MKUtil.Vector2(0, topMinY), new MKUtil.Vector2(worldWidth - 1, worldHeight - 1));
                carn.position.x = spawn.x;
                carn.position.y = spawn.y;
            }

            for (int i = 0; i < scavengers.Count; i++)
            {
                var s = scavengers[i];
                s.Reset(); // reset first
                var spawn = RandomizePositionBetween(new MKUtil.Vector2(0, 0), new MKUtil.Vector2(worldWidth - 1, worldHeight - 1));
                s.position.x = spawn.x;
                s.position.y = spawn.y;

            }
        }

        private void EpochHerbivores()
        {

            var regenIndices = new List<int>();
            float totalFitness = 0f;

            for (int i = 0; i < herbivores.Count; i++)
            {
                var h = herbivores[i];
                h.ApplyFitness();

                totalFitness += (h.moveFoodBrain?.fitness ?? 0f)
                              + (h.eatBrain?.fitness ?? 0f)
                              + (h.moveToEscapeBrain?.fitness ?? 0f)
                              + (h.stateBrain?.fitness ?? 0f);


                if (h.hasEaten|| (h.lives>0)) //|| h.lives > 00&&h.position.y<36&&h.position.y>12
                {
                    regenIndices.Add(i);
                }
                else
                {
                    h.moveFoodBrain.fitness = 0f;
                    h.eatBrain.fitness = 0f;
                    h.moveToEscapeBrain.fitness = 0f;
                    h.stateBrain.fitness = 0f;

                    h.moveFoodBrain.fitnessReward = 0f;
                    h.eatBrain.fitnessReward = 0f;
                    h.moveToEscapeBrain.fitnessReward = 0f;
                    h.stateBrain.fitnessReward = 0f;
                }
            }

            survivingHerbs = regenIndices.Count;
            UnityEngine.Debug.Log("Herb regen (eat or survive): " + survivingHerbs);

            averageHerbFitness = herbivores.Count < 1 ? 0f : totalFitness / herbivores.Count;

            bool isGenerationDead = (survivingHerbs <= 1);

            void EpochFromRegen(List<NeuralNetwork> brains, NeuralData data)
            {
                if (brains == null || brains.Count == 0) return;

                if (isGenerationDead || regenIndices.Count <= 1)
                {
                    EpochSingle(brains, true, data);
                    return;
                }

                var allGenomes = GeneticAlgorithm.GetGenomes(brains);
                var subset = new Genome[regenIndices.Count];
                for (int ri = 0; ri < regenIndices.Count; ri++)
                    subset[ri] = allGenomes[regenIndices[ri]];

                GeneticAlgorithm ga = (data != null)
                    ? new GeneticAlgorithm(data.eliteCount, data.mutationChance, data.mutationRate)
                    : GenAl;

                Genome[] offspringSubset = ga.Epoch(subset);
                if (data != null) data.lastGenome = offspringSubset;

                // Expand offspring to full population by cycling through the subset
                var expanded = new Genome[brains.Count];
                int k = 0;
                for (int i = 0; i < expanded.Length; i++)
                {
                    expanded[i] = offspringSubset[k];
                    k = (k + 1) % offspringSubset.Length;
                }

                for (int i = 0; i < brains.Count && i < expanded.Length; i++)
                {
                    brains[i].SetWeights(expanded[i].genome);
                    if (i < herbivores.Count)
                        herbivores[i].SetBrain(expanded[i], brains[i]);
                }
            }

            EpochFromRegen(herbStateBrain, herbStateBrainData);
            EpochFromRegen(herbMoveBrain, herbMoveBrainData);
            EpochFromRegen(herbEatBrain, herbEatBrainData);
            EpochFromRegen(herbEscapeBrain, herbEscapeBrainData);

            foreach (KeyValuePair<uint, NeuralNetwork> e in entities)
            {
                ECSManager.GetComponent<InputLayerComponent>(e.Key).layer = e.Value.GetInputLayer();
                ECSManager.GetComponent<HiddenLayerComponent>(e.Key).hiddenLayers = e.Value.GetHiddenLayers();
                ECSManager.GetComponent<OutputLayerComponent>(e.Key).layer = e.Value.GetOutputLayer();
            }
        }

        private void EpochCarnivores()
        {
            int count = 0;
            float totalFitness = 0f;
            
            foreach (Carnivore current in carnivores)
            {
                current.ApplyFitness();

                if (current.hasEaten || current.eatenCount > 0)
                {
                    count++;

                }
                else
                {
                    current.moveBrain.fitness = 0f;
                    current.eatBrain.fitness = 0f;
                }

                totalFitness += current.moveBrain.fitness;
            }

            bool isGenerationDead = (count <= 1);
            averageCarnFitness = carnivores.Count == 0 ? 0f : totalFitness / carnivores.Count;

  
            EpochSingleCarnivores(carnStateBrain, isGenerationDead, carnStateBrainData);
            EpochSingleCarnivores(carnMoveBrain, isGenerationDead, carnMoveBrainData);
            EpochSingleCarnivores(carnEatBrain, isGenerationDead, carnEatBrainData);
        }

        private void EpochScavengers()
        {
            // only epoch if we have brains present
            if (scavFlockBrain != null && scavFlockBrain.Count > 0)
            {
                GeneticAlgorithm gaFlock = (scavFlockBrainData != null)
                    ? new GeneticAlgorithm(scavFlockBrainData.eliteCount, scavFlockBrainData.mutationChance, scavFlockBrainData.mutationRate)
                    : GenAl;

                Genome[] newGenomes = gaFlock.Epoch(GeneticAlgorithm.GetGenomes(scavFlockBrain));
                if (scavFlockBrainData != null) scavFlockBrainData.lastGenome = newGenomes;

                for (int i = 0; i < scavFlockBrain.Count; i++)
                {
                    scavFlockBrain[i].SetWeights(newGenomes[i].genome);
                    if (i < scavengers.Count)
                        scavengers[i].SetBrain(newGenomes[i], scavFlockBrain[i]);
                }
            }

            if (scavStateBrain != null && scavStateBrain.Count > 0)
            {
                GeneticAlgorithm gaState = (scavStateBrainData != null)
                    ? new GeneticAlgorithm(scavStateBrainData.eliteCount, scavStateBrainData.mutationChance, scavStateBrainData.mutationRate)
                    : GenAl;

                Genome[] newGenomes = gaState.Epoch(GeneticAlgorithm.GetGenomes(scavStateBrain));
                if (scavStateBrainData != null) scavStateBrainData.lastGenome = newGenomes;

                for (int i = 0; i < scavStateBrain.Count; i++)
                {
                    scavStateBrain[i].SetWeights(newGenomes[i].genome);
                    if (i < scavengers.Count)
                        scavengers[i].SetBrain(newGenomes[i], scavStateBrain[i]);
                }
            }

            // update ECS components for all entities (reuse existing loop)
            foreach (KeyValuePair<uint, NeuralNetwork> e in entities)
            {
                ECSManager.GetComponent<InputLayerComponent>(e.Key).layer = e.Value.GetInputLayer();
                ECSManager.GetComponent<HiddenLayerComponent>(e.Key).hiddenLayers = e.Value.GetHiddenLayers();
                ECSManager.GetComponent<OutputLayerComponent>(e.Key).layer = e.Value.GetOutputLayer();
            }
        }

        void EpochSingle(List<NeuralNetwork> brains, bool exctinct, NeuralData brainData) {
            if (brains == null || brains.Count == 0) return;

            if (exctinct) {
                Genome[] prevGenomes = GeneticAlgorithm.GetGenomes(brains);
                if (brainData != null) brainData.lastGenome = prevGenomes;

                int elite = brainData != null ? brainData.eliteCount : 6;
                double increasedMutationChance = brainData != null
                    ? Math.Min(1.0, brainData.mutationChance * 2.0 + 0.1)
                    : 0.25;
                double increasedMutationRate = brainData != null
                    ? Math.Min(1.0, brainData.mutationRate * 2.0 + 0.1)
                    : 0.6;

                GeneticAlgorithm ga = new GeneticAlgorithm(elite, (float)increasedMutationChance, (float)increasedMutationRate);
                Genome[] newGenomes = ga.Epoch(prevGenomes);
                if (brainData != null) brainData.lastGenome = newGenomes;

                for (int i = 0; i < brains.Count && i < newGenomes.Length; i++) {
                    brains[i].SetWeights(newGenomes[i].genome);
                    if (i < herbivores.Count)
                        herbivores[i].SetBrain(newGenomes[i], brains[i]);
                }
            } else {
                // Run GA over the entire population so improvements propagate to all agents.
                GeneticAlgorithm ga = (brainData != null)
                    ? new GeneticAlgorithm(brainData.eliteCount, brainData.mutationChance, brainData.mutationRate)
                    : GenAl;

                Genome[] newGenomes = ga.Epoch(GeneticAlgorithm.GetGenomes(brains));
                if (brainData != null) brainData.lastGenome = newGenomes;

                for (int i = 0; i < brains.Count && i < newGenomes.Length; i++) {
                    brains[i].SetWeights(newGenomes[i].genome);
                    if (i < herbivores.Count)
                        herbivores[i].SetBrain(newGenomes[i], brains[i]);
                }

                // Do NOT randomize the non-eaters here; let GA offspring replace them.
            }

            foreach (KeyValuePair<uint, NeuralNetwork> e in entities) {
                ECSManager.GetComponent<InputLayerComponent>(e.Key).layer = e.Value.GetInputLayer();
                ECSManager.GetComponent<HiddenLayerComponent>(e.Key).hiddenLayers = e.Value.GetHiddenLayers();
                ECSManager.GetComponent<OutputLayerComponent>(e.Key).layer = e.Value.GetOutputLayer();
            }
        }

        // updated: carnivore version with extinction handling
        void EpochSingleCarnivores(List<NeuralNetwork> brains, bool exctinct, NeuralData brainData)
        {
            if (brains == null || brains.Count == 0) return;

            if (exctinct)
            {
               
                    Genome[] prevGenomes = GeneticAlgorithm.GetGenomes(brains);
                    if (brainData != null) brainData.lastGenome = prevGenomes;

                    SaveContigencyData(currentGeneration);

                    int elite = brainData != null ? brainData.eliteCount : 6;
                    double increasedMutationChance = brainData != null
                        ? Math.Min(1.0, brainData.mutationChance * 2.0 + 0.1)
                        : 0.25;
                    double increasedMutationRate = brainData != null
                        ? Math.Min(1.0, brainData.mutationRate * 2.0 + 0.1)
                        : 0.6;

                    GeneticAlgorithm ga = new GeneticAlgorithm(elite, (float)increasedMutationChance, (float)increasedMutationRate);

                    Genome[] newGenomes = ga.Epoch(prevGenomes);
                    if (brainData != null) brainData.lastGenome = newGenomes;

                    for (int i = 0; i < brains.Count && i < newGenomes.Length; i++)
                    {
                        brains[i].SetWeights(newGenomes[i].genome);
                        if (i < carnivores.Count)
                            carnivores[i].SetBrain(newGenomes[i], brains[i]);
                    }
                 


            }
            else
            {
                GeneticAlgorithm ga;
                if (brainData != null)
                {
                    ga = new GeneticAlgorithm(brainData.eliteCount, brainData.mutationChance, brainData.mutationRate);
                }
                else
                {
                    ga = GenAl;
                }

                Genome[] newGenomes = ga.Epoch(GeneticAlgorithm.GetGenomes(brains));
                if (brainData != null) brainData.lastGenome = newGenomes;

                for (int i = 0; i < brains.Count; i++)
                {
                    brains[i].SetWeights(newGenomes[i].genome);
                    if (i < carnivores.Count)
                        carnivores[i].SetBrain(newGenomes[i], brains[i]);
                }
            }

            foreach (KeyValuePair<uint, NeuralNetwork> e in entities)
            {
                ECSManager.GetComponent<InputLayerComponent>(e.Key).layer = e.Value.GetInputLayer();
                ECSManager.GetComponent<HiddenLayerComponent>(e.Key).hiddenLayers = e.Value.GetHiddenLayers();
                ECSManager.GetComponent<OutputLayerComponent>(e.Key).layer = e.Value.GetOutputLayer();
            }
        }
        void CreateEntities()
        {
            int worldWidth = Math.Max(1, (int)(grid.gridSize.x * grid.cellSize));
            int worldHeight = Math.Max(1, (int)(grid.gridSize.y * grid.cellSize));

            // Las plantas estan en el 50% central del mapa en Y (25-75%)
            int minY = worldHeight / 4;
            int maxY = (worldHeight * 3) / 4;
            if (maxY <= minY)
            {
                minY = 0;
                maxY = worldHeight;
            }
            maxPlants = maxHerbivores * 2;
            for (int i = 0; i < maxPlants; i++)
            {
                MKUtil.Vector2 pos = new MKUtil.Vector2();
                pos.x = random.Next(0, worldWidth);
 
                pos.y = random.Next(minY, maxY);

                Plant newPlant = new Plant(pos);
                grid.AddPlant(newPlant);
            }

            //Spawn en banda 0-25% del mapa
            int bottomMaxY = Math.Max(0, (int)(worldHeight / 4f) - 1);
            for (int i = 0; i < maxHerbivores; i++)
            {
                Herbivore newHerbivore = new Herbivore(this, grid, herbModel[0].CreateBrain(), herbModel[1].CreateBrain(), herbModel[3].CreateBrain(), herbModel[2].CreateBrain());
                var spawn = RandomizePositionBetween(new MKUtil.Vector2(0, 0), new MKUtil.Vector2(worldWidth - 1, bottomMaxY));
                newHerbivore.position.x = spawn.x;
                newHerbivore.position.y = spawn.y;
                herbivores.Add(newHerbivore);

                herbStateBrain.Add(newHerbivore.stateBrain);
                herbMoveBrain.Add(newHerbivore.moveFoodBrain);
                herbEatBrain.Add(newHerbivore.eatBrain);
                herbEscapeBrain.Add(newHerbivore.moveToEscapeBrain);
            }

            //Spawn en banda 75-100% del mapa
            int topMinY = Math.Max(0, (int)((worldHeight * 3f) / 4f));
            int topMaxY = Math.Max(0, worldHeight - 1);
            for (int i = 0; i < maxCarnCount; i++)
            {
                Carnivore newCarnivore = new Carnivore(this, grid, carnModel[0].CreateBrain(), carnModel[1].CreateBrain(), carnModel[2].CreateBrain());
                var spawn = RandomizePositionBetween(new MKUtil.Vector2(0, topMinY), new MKUtil.Vector2(worldWidth - 1, topMaxY));
                newCarnivore.position.x = spawn.x;
                newCarnivore.position.y = spawn.y;
                carnivores.Add(newCarnivore);

                carnStateBrain.Add(newCarnivore.stateBrain);
                carnMoveBrain.Add(newCarnivore.moveBrain);
                carnEatBrain.Add(newCarnivore.eatBrain);
            }


                // scavengers: only create if models were provided
                if (scavModel != null && scavModel.Count >= 2)
                {
                    for (int i = 0; i < maxScavengers; i++)
                    {
                        Scavenger s = new Scavenger(this, grid, scavModel[0].CreateBrain(), scavModel[1].CreateBrain());
                        var spawn = RandomizePositionBetween(new MKUtil.Vector2(0, 0), new MKUtil.Vector2(worldWidth - 1, worldHeight - 1));

                        s.position.x = spawn.x;
                        s.position.y = spawn.y;

                        s.worldPos = new Vector2f(spawn.x, spawn.y);

                        scavengers.Add(s);

                        if (s.stateBrain != null) scavStateBrain.Add(s.stateBrain);
                        if (s.flockingBrain != null) scavFlockBrain.Add(s.flockingBrain);
                    }
                }
            
        }
        private void CreateECSEntities()
        {
            for (int i = 0; i < maxHerbivores; i++)
            {
                CreateEntity(herbivores[i].stateBrain);
                CreateEntity(herbivores[i].moveFoodBrain);
                CreateEntity(herbivores[i].eatBrain);
                CreateEntity(herbivores[i].moveToEscapeBrain);
            }
            for (int i = 0; i < maxCarnCount; i++)
            {
                CreateEntity(carnivores[i].stateBrain);
                CreateEntity(carnivores[i].moveBrain);
                CreateEntity(carnivores[i].eatBrain);
            }

            for (int i = 0; i < scavengers.Count; i++)
            {
                var s = scavengers[i];
                if (s.stateBrain != null) CreateEntity(s.stateBrain);
                if (s.flockingBrain != null) CreateEntity(s.flockingBrain);
            }
        }
        private void CreateEntity(NeuralNetwork brain)
        {
            uint entityID = ECSManager.CreateEntity();
            ECSManager.AddComponent<InputLayerComponent>(entityID, new InputLayerComponent(brain.GetInputLayer()));
            ECSManager.AddComponent<HiddenLayerComponent>(entityID, new HiddenLayerComponent(brain.GetHiddenLayers()));
            ECSManager.AddComponent<OutputLayerComponent>(entityID, new OutputLayerComponent(brain.GetOutputLayer()));

            // Use a fresh output array sized to the NN's final layer to avoid accidental sharing before first tick
            int lastNeurons = brain.layers[brain.layers.Count - 1].NeuronsCount;
            ECSManager.AddComponent<OutputComponent>(entityID, new OutputComponent(new float[lastNeurons]));

            ECSManager.AddComponent<InputComponent>(entityID, new InputComponent(brain.inputs, brain.inputsCount));
            ECSManager.AddComponent<BiasComponent>(entityID, new BiasComponent(brain.bias));
            ECSManager.AddComponent<SigmoidComponent>(entityID, new SigmoidComponent(brain.p));
            ECSManager.AddComponent<ActiveComponent>(entityID, new ActiveComponent(true));

            entities.Add(entityID, brain);
        }

        public void SetBrainActive(NeuralNetwork brain, bool active)
        {
            foreach (var kv in entities)
            {
                if (kv.Value == brain)
                {
                    var ac = ECSManager.GetComponent<ActiveComponent>(kv.Key);
                    ac.active = active;
                    break;
                }
            }
        }

        private void UpdateInputs()
        {
            foreach (KeyValuePair<uint, NeuralNetwork> entity in entities)
            {
                InputComponent inputComponent = ECSManager.GetComponent<InputComponent>(entity.Key);
                inputComponent.inputs = entity.Value.inputs;              

            }
        }
        public void UpdateOutputs(float deltaTime)
        {
            foreach (KeyValuePair<uint, NeuralNetwork> entity in entities)
            {
                OutputComponent output = ECSManager.GetComponent<OutputComponent>(entity.Key);
                entity.Value.outputs = output.output;
            }

            foreach (Herbivore current in herbivores)
            {
                current.Update(deltaTime);
            }

            foreach (Carnivore current in carnivores)
            {
                current.Update(deltaTime);
            }

            foreach (Scavenger current in scavengers)
            {
                current.Update(deltaTime);
            }
        }

        public void SettingBrain(float deltaTime)
        {
            foreach (Herbivore current in herbivores)
            {
                current.SettingBrainUpdate(deltaTime);
            }
            foreach (Carnivore current in carnivores)
            {       
                current.SettingBrainUpdate(deltaTime);
            }
            foreach (Scavenger current in scavengers)
            {
                current.SettingBrainUpdate(deltaTime);
            }
        }

        public MKUtil.Vector2 GetNearestPlantPosition(MKUtil.Vector2 position)
        {

            Plant resultPlant = grid.plants[0];
            float num = (resultPlant.position.x - position.x) * (resultPlant.position.x - position.x) + (resultPlant.position.y - position.y) * (resultPlant.position.y - position.y);
            foreach (Plant plant in grid.plants)
            {
                float num2 = (plant.position.x - position.x) * (plant.position.x - position.x) + (plant.position.y - position.y) * (plant.position.y - position.y);
                if (num2 < num)
                {
                    num = num2;
                    resultPlant = plant;
                }
            }

            return resultPlant.position;
        }
        public Plant GetPlantByPosition(MKUtil.Vector2 position)
        {
            foreach (Plant plant in grid.plants)
            {
                if (plant.position.x == position.x && plant.position.y == position.y)
                {
                    return plant;
                }
            }
            return null;
        }

        public MKUtil.Vector2 GetNearestCarnivorePosition(MKUtil.Vector2 position)
        {
            Carnivore resultCarn = carnivores[0];
            float num = (resultCarn.position.x - position.x) * (resultCarn.position.x - position.x) + (resultCarn.position.y - position.y) * (resultCarn.position.y - position.y);
            foreach (Carnivore carn in carnivores)
            {
                float num2 = (carn.position.x - position.x) * (carn.position.x - position.x) + (carn.position.y - position.y) * (carn.position.y - position.y);
                if (num2 < num)
                {
                    num = num2;
                    resultCarn = carn;
                }
            }
            return resultCarn.position;
        }
        public Carnivore GetCarnivoreByPosition(MKUtil.Vector2 position)
        {
            foreach (Carnivore carn in carnivores)
            {
                if (carn.position.x == position.x && carn.position.y == position.y)
                {
                    return carn;
                }
            }
            return null;
        }

        public MKUtil.Vector2 GetNearestHerbivorePosition(MKUtil.Vector2 position)
        {
            Herbivore resultHerb = herbivores[0];
            float num = (resultHerb.position.x - position.x) * (resultHerb.position.x - position.x) + (resultHerb.position.y - position.y) * (resultHerb.position.y - position.y);
            foreach (Herbivore herb in herbivores)
            {
                float num2 = (herb.position.x - position.x) * (herb.position.x - position.x) + (herb.position.y - position.y) * (herb.position.y - position.y);
                if (num2 < num)
                {
                    num = num2;
                    resultHerb = herb;
                }
            }
            return resultHerb.position;
        }
        public Herbivore GetHerbivoreByPosition(MKUtil.Vector2 position)
        {
            foreach (Herbivore herb in herbivores)
            {
                if (herb.position.x == position.x && herb.position.y == position.y)
                {
                    return herb;
                }
            }
            return null;
        }

        public List<Scavenger> GetNearestScavs(Vector2f origin, int count)
        {
            var result = new List<Scavenger>();
            if (scavengers == null || scavengers.Count == 0 || count <= 0)
                return result;

            var distances = new List<KeyValuePair<Scavenger, float>>(scavengers.Count);
            foreach (var s in scavengers)
            {
                if (s == null) continue;

                float dx = s.worldPos.x - origin.x;
                float dy = s.worldPos.y - origin.y;
                float d2 = dx * dx + dy * dy;
                distances.Add(new KeyValuePair<Scavenger, float>(s, d2));
            }

            distances.Sort((a, b) => a.Value.CompareTo(b.Value));

            int take = Math.Min(count, distances.Count);
            for (int i = 0; i < take; i++)
                result.Add(distances[i].Key);

            return result;
        }
        public List<Scavenger> GetNearestScavengers(MKUtil.Vector2 position, int count)
        {
            return GetNearestScavs(new Vector2f(position.x, position.y), count);
        }
        private void RandomizePlantsPositions()
        {
            if (grid.plants == null || grid.plants.Count == 0) return;

            System.Random r = new System.Random();

            int worldWidth = Math.Max(1, (int)(grid.gridSize.x * grid.cellSize));
            int worldHeight = Math.Max(1, (int)(grid.gridSize.y * grid.cellSize));

            // Central vertical band (25%..75%)
            int minY = worldHeight / 4;
            int maxY = (worldHeight * 3) / 4;
            if (maxY <= minY)
            {
                minY = 0;
                maxY = worldHeight;
            }

            foreach (var plant in grid.plants)
            {
                int x = r.Next(0, worldWidth);
                int y = r.Next(minY, maxY);
                plant.position = new MKUtil.Vector2(x, y);

                plant.currentFood = plant.maxFood;
            }
        }

        private void RecreatePlants()
        {
            if (grid.plants != null && grid.plants.Count > 0)
            {
                for (int i = grid.plants.Count - 1; i >= 0; i--)
                {
                    Plant p = grid.plants[i];
                    grid.RemovePlant(p);
                }
            }

            System.Random r = new System.Random();
            int worldWidth = Math.Max(1, (int)(grid.gridSize.x * grid.cellSize));
            int worldHeight = Math.Max(1, (int)(grid.gridSize.y * grid.cellSize));

            // Central vertical band (25%..75%)
            int minY = worldHeight / 4;
            int maxY = (worldHeight * 3) / 4;
            if (maxY <= minY)
            {
                minY = 0;
                maxY = worldHeight;
            }

            for (int i = 0; i < maxPlants; i++)
            {
                MKUtil.Vector2 pos = new MKUtil.Vector2();
                pos.x = r.Next(0, worldWidth);
                pos.y = r.Next(minY, maxY);

                Plant newPlant = new Plant(pos);
                grid.AddPlant(newPlant);
            }
        }

        // helper: randomize an integer grid position between two corners (inclusive)
        public MKUtil.Vector2 RandomizePositionBetween(MKUtil.Vector2 a, MKUtil.Vector2 b)
        {
            int minX = Math.Min(a.x, b.x);
            int maxX = Math.Max(a.x, b.x);
            int minY = Math.Min(a.y, b.y);
            int maxY = Math.Max(a.y, b.y);

            // Ensure bounds are valid
            if (maxX < minX) maxX = minX;
            if (maxY < minY) maxY = minY;

            int x = random.Next(minX, maxX + 1);
            int y = random.Next(minY, maxY + 1);
            return new MKUtil.Vector2(x, y);
        }
        // -----------------------
        // Save helpers
        // -----------------------
        public void SaveSimulationData(int generation)
        {
            if (epochData == null || epochData.Count == 0) return;

            try
            {
                // Use application's executable directory for saves and ToLoad folder at same level.
                string appBase = AppDomain.CurrentDomain.BaseDirectory;
                string savesDir = Path.Combine(appBase, "saves");
                string toLoadDir = Path.Combine(appBase, "ToLoad");

                // Ensure both folders exist (ToLoad created so user can drop files there; they can also manually place files)
                Directory.CreateDirectory(savesDir);
                Directory.CreateDirectory(toLoadDir);

                for (int i = 0; i < epochData.Count; i++)
                {
                    var nd = epochData[i];
                    if (nd == null) continue;

                    var data = SaveSystem.FromNeuralData(nd);
                    if (data == null) continue;

                    string role = GetRoleName(nd);
                    string fileName = $"brain_{role}_gen{generation}_idx{i}.json";
                    string path = Path.Combine(savesDir, fileName);


                    SaveSystem.SaveBrain(path, data, prettyPrint: true);

                }
            }
            catch (Exception ex)
            {
               
            }
        }

        public void SaveContigencyData(int generation)
        {
            if (epochData == null || epochData.Count == 0) return;

            try
            {
                string appBase = AppDomain.CurrentDomain.BaseDirectory;
                string contingencyDir = Path.Combine(appBase, "Contigency");

                Directory.CreateDirectory(contingencyDir);

                var existingFiles = Directory.GetFiles(contingencyDir, "*", SearchOption.TopDirectoryOnly);
                foreach (var f in existingFiles)
                {
                    try
                    {
                        File.Delete(f);
                    }
                    catch { 
                        
                    }
                }

                // Save one file per NeuralData role. Filename does NOT include generation/index so it stays a single copy.
                for (int i = 0; i < epochData.Count; i++)
                {
                    var nd = epochData[i];
                    if (nd == null) continue;

                    var data = SaveSystem.FromNeuralData(nd);
                    if (data == null) continue;

                    string role = GetRoleName(nd);
                    // single copy per role: same filename every time
                    string fileName = $"brain_{role}.json";
                    string path = Path.Combine(contingencyDir, fileName);


                    SaveSystem.SaveBrain(path, data, prettyPrint: true);

                }
            }
            catch (Exception ex)
            {
               
            }
        }

        private string GetRoleName(NeuralData nd)
        {
            if (nd == null) return "unknown";
            if (nd == herbStateBrainData) return "herb_state";
            if (nd == herbMoveBrainData) return "herb_move";
            if (nd == herbEatBrainData) return "herb_eat";
            if (nd == herbEscapeBrainData) return "herb_escape";
            if (nd == carnStateBrainData) return "carn_state";
            if (nd == carnMoveBrainData) return "carn_move";
            if (nd == carnEatBrainData) return "carn_eat";
            if (nd == scavStateBrainData) return "scav_state";
            if (nd == scavFlockBrainData) return "scav_flock";
            return "generic";
        }


        public bool LoadSimulationData(int generation)
        {
            bool appliedAny = false;

            // Read from the App executable folder's ToLoad directory.
            string appBase = AppDomain.CurrentDomain.BaseDirectory;
            string toLoadDir = Path.Combine(appBase, "ToLoad");

            if (!Directory.Exists(toLoadDir))
            {
                return false;
            }

            // Match files saved by SaveSimulationData: brain_{role}_gen{generation}_idx{i}.json
            var files = Directory.GetFiles(toLoadDir, $"*gen{generation}_*.json");
            foreach (var file in files)
            {
                var bs = SaveSystem.LoadBrain(file);
                if (bs == null) continue;

                // Parse role from filename "brain_{role}_gen..."
                string fname = Path.GetFileName(file);
                string role = "unknown";
                int start = fname.IndexOf("brain_");
                if (start >= 0)
                {
                    start += "brain_".Length;
                    int end = fname.IndexOf("_gen", start);
                    if (end > start)
                        role = fname.Substring(start, end - start);
                }

                // Convert to NeuralData to pick up GA params and (optionally) brain structure
                var loadedND = SaveSystem.ToNeuralData(bs);

                // Reconstruct flattened weights array from LayerWeights (same logic used in SaveSystem.ToNeuralNetwork)
                float[] flatWeights = null;
                if (bs.LayerWeights != null && bs.LayerWeights.Count > 0)
                {
                    int total = bs.LayerWeights.Sum(l => (l.Weights?.Length) ?? 0);
                    if (total > 0)
                    {
                        flatWeights = new float[total];
                        int off = 0;
                        foreach (var lw in bs.LayerWeights)
                        {
                            if (lw.Weights == null) continue;
                            Array.Copy(lw.Weights, 0, flatWeights, off, lw.Weights.Length);
                            off += lw.Weights.Length;
                        }
                    }
                }

                // Map role -> target list and NeuralData reference
                List<NeuralNetwork> targetList = null;
                NeuralData targetNd = null;
                switch (role)
                {
                    case "herb_state":
                        targetList = herbStateBrain;
                        targetNd = herbStateBrainData;
                        break;
                    case "herb_move":
                        targetList = herbMoveBrain;
                        targetNd = herbMoveBrainData;
                        break;
                    case "herb_eat":
                        targetList = herbEatBrain;
                        targetNd = herbEatBrainData;
                        break;
                    case "herb_escape":
                        targetList = herbEscapeBrain;
                        targetNd = herbEscapeBrainData;
                        break;
                    case "carn_state":
                        targetList = carnStateBrain;
                        targetNd = carnStateBrainData;
                        break;
                    case "carn_move":
                        targetList = carnMoveBrain;
                        targetNd = carnMoveBrainData;
                        break;
                    case "carn_eat":
                        targetList = carnEatBrain;
                        targetNd = carnEatBrainData;
                        break;
                    case "scav_state":
                        targetList = scavStateBrain;
                        targetNd = scavStateBrainData;
                        break;
                    case "scav_flock":
                        targetList = scavFlockBrain;
                        targetNd = scavFlockBrainData;
                        break;
                    default:
                        targetList = null;
                        targetNd = null;
                        break;
                }

                // Apply GA params to the NeuralData object if present
                if (loadedND != null && targetNd != null)
                {
                    targetNd.eliteCount = loadedND.eliteCount;
                    targetNd.mutationChance = loadedND.mutationChance;
                    targetNd.mutationRate = loadedND.mutationRate;
                    targetNd.generationCount = loadedND.generationCount;
                }

                // Apply weights to each runtime brain instance so agent references remain valid
                if (targetList != null && flatWeights != null && flatWeights.Length > 0)
                {
                    for (int i = 0; i < targetList.Count; i++)
                    {                        
                        targetList[i].SetWeights(flatWeights);
                        // Optionally restore inputs/outputs arrays if present in file
                        if (bs.Inputs != null) targetList[i].inputs = (float[])bs.Inputs.Clone();
                        if (bs.Outputs != null) targetList[i].outputs = (float[])bs.Outputs.Clone();                       
                    }

                    // Update ECS components for any entities that use these brains
                    foreach (KeyValuePair<uint, NeuralNetwork> e in entities)
                    {
                        ECSManager.GetComponent<InputLayerComponent>(e.Key).layer = e.Value.GetInputLayer();
                        ECSManager.GetComponent<HiddenLayerComponent>(e.Key).hiddenLayers = e.Value.GetHiddenLayers();
                        ECSManager.GetComponent<OutputLayerComponent>(e.Key).layer = e.Value.GetOutputLayer();
                    }

                    appliedAny = true;
                }
                else
                {
                    // If file contained only GA params and no explicit weights, log that the params were imported
                    if (targetNd != null)
                    {
                        
                        appliedAny = true;
                    }
                }
            }

            return appliedAny;
        }

        public MKUtil.Vector2 GetNearestCarcass(MKUtil.Vector2 position)
        {
            Herbivore resultHerb = null;
            float bestDistSq = float.MaxValue;

            // A carcass is any herbivore that is dead or explicitly marked edible for scavengers.
            foreach (Herbivore herb in herbivores)
            {
                if (herb == null) continue;

                bool isCarcass = (herb.lives <= 0) || herb.canBeEatenByScav || herb.CanBeEaten();
                if (!isCarcass) continue;

                float dx = herb.position.x - position.x;
                float dy = herb.position.y - position.y;
                float distSq = dx * dx + dy * dy;

                if (distSq < bestDistSq)
                {
                    bestDistSq = distSq;
                    resultHerb = herb;
                }
            }

            if (resultHerb == null)
                return position;

            return resultHerb.position;
        }
    }
}
