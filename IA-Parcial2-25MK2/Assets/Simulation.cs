using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using IA_Library_MK2.ECS;
using IA_Library_MK2.Entities;
using IA_Library_MK2.NN;
using MKUtil;
using MKFinal.Navigation;
using MKFinal.Navigation.Graph;
using MKFinal.Utils;
using MKFinal.World;
using MKFinal.Entities;
using MKFinal.NN;
using VoronoiCoordinate = MKFinal.Utils.Utils.Vector2Int;

namespace IA_Library_MK2
{
    public class Simulation
    {
        public Graph<MapNode> graph;

        private const int WoodAmountPerNode = 100;
        private const int FoodAmountPerLake = 100;
        private const int GoldAmountPerNode = 100;
        private const int GoldMineCount = 30;
        private int maxWoodNodes = 45;

        GeneticAlgorithm GenAl = new GeneticAlgorithm(6, 0.1f, 0.5f);
        private bool trainingOnly;
        private int maxHerbivores = 40;
        private int maxCarnCount = 15;

        int maxTurnsPerGen = 50;
        public int currentGeneration = 1;
        public int currentTurn = 0;


        public float averageHerbFitness = 0f;
        public float averageCarnFitness = 0f;

        private const float CarnivoreKillFitnessBonus = 1000f;
        private const float CarnivoreEatFitnessBonus = 2000f;

        private float bestHerbAverageFitness = float.NegativeInfinity;
        private float bestCarnAverageFitness = float.NegativeInfinity;

        private Dictionary<uint, NeuralNetwork> AIentities = new Dictionary<uint, NeuralNetwork>();

        // Freeze herbivore movement support
        private const int HerbivoreFreezeGenerations = 400;

        public bool IsHerbivoreMovementFrozen
        {
            get { return currentGeneration <= HerbivoreFreezeGenerations; }
        }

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


        //Epoch stuff
        List<NeuralData> epochData = new List<NeuralData>();
        private System.Random random = new System.Random();

        public List<TownCenter> townCenters = new List<TownCenter>();
        public List<Wonder> wonders = new List<Wonder>();


        public Dictionary<VoronoiCoordinate, VoronoiCoordinate> foodVoronoi = new Dictionary<VoronoiCoordinate, VoronoiCoordinate>();
        public Dictionary<VoronoiCoordinate, VoronoiCoordinate> goldVoronoi = new Dictionary<VoronoiCoordinate, VoronoiCoordinate>();
        public Dictionary<VoronoiCoordinate, VoronoiCoordinate> woodVoronoi = new Dictionary<VoronoiCoordinate, VoronoiCoordinate>();
        public Dictionary<VoronoiCoordinate, VoronoiCoordinate> depletedWoodVoronoi = new Dictionary<VoronoiCoordinate, VoronoiCoordinate>();
        public Dictionary<VoronoiCoordinate, VoronoiCoordinate> refugeVoronoi = new Dictionary<VoronoiCoordinate, VoronoiCoordinate>();

        public List<MapNode> trainingWoodNodes = new List<MapNode>();

        public Simulation(
            Graph<MapNode> graph,
            int maxTurns,
            List<BrainModel> herbModels,
            List<BrainModel> carnModels = null,
            List<BrainModel> scavModels = null,
            bool trainingOnly = false,
            int herbivoreCount = 40,
            int carnivoreCount = 15)
        {
            this.graph = graph;
            maxTurnsPerGen = maxTurns;
            this.herbModel = herbModels;
            this.carnModel = carnModels;
            this.trainingOnly = trainingOnly;
            maxHerbivores = Math.Max(1, herbivoreCount);
            maxCarnCount = Math.Max(1, carnivoreCount);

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
                herbEscapeBrainData = new NeuralData
                {
                    brainStructure = herbModel[2].CreateBrain()
                };
                herbEatBrainData = new NeuralData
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

            if (carnModel != null && carnModel.Count >= 3)
            {
                int carnivoreEliteCount = Math.Min(1, Math.Max(0, maxCarnCount - 1));

                carnStateBrainData = new NeuralData
                {
                    eliteCount = carnivoreEliteCount,
                    brainStructure = carnModel[0].CreateBrain()
                };
                carnMoveBrainData = new NeuralData
                {
                    eliteCount = carnivoreEliteCount,
                    brainStructure = carnModel[1].CreateBrain()
                };
                carnEatBrainData = new NeuralData
                {
                    eliteCount = carnivoreEliteCount,
                    brainStructure = carnModel[2].CreateBrain()
                };

                epochData.Add(carnStateBrainData);
                epochData.Add(carnMoveBrainData);
                epochData.Add(carnEatBrainData);
            }

            ECSManager.Init();
            CreateEntities();

            if (trainingOnly)
            {
                foreach (MapNode node in graph.nodes)
                {
                    ResourceNode resource = node.ResourceNode;

                    if (resource != null &&
                        resource.Kind == ResourceKind.Wood &&
                        !resource.IsDepleted)
                    {
                        resource.Extract(resource.Amount);
                    }
                }
            }
            CreateECSEntities();

            if (!trainingOnly)
            {
                CreateTownCenters();
                SubscribeToResourceDepletion();
                ComputeVoronoi();
                CreateStartingVillagers();
                PlaceWondersForBuilders();
            }

        }
        public void UpdateSimulation(float deltaTime)
        {
            if (trainingOnly)
            {
                if (currentTurn < maxTurnsPerGen)
                {
                    SettingBrain(deltaTime);
                    UpdateInputs();
                    ECSManager.Tick(deltaTime);
                    UpdateOutputs(deltaTime);
                    currentTurn++;
                }
                else
                {
                    Epoch();
                    NewGeneration();
                }
                return;
            }

            if (currentTurn < maxTurnsPerGen)
            {
                TickTownUnits(deltaTime);
                currentTurn++;
            }
            else
            {
                currentTurn = 0;
            }
        }

        private void Epoch()
        {
            foreach (NeuralData DNA in epochData)
            {
                if (DNA != null)
                    DNA.generationCount = currentGeneration;
            }

            if (EpochPerEntity)
            {
                EpochSpeciesAgentsHerbivores();
                EpochSpeciesAgentsCarnivores();
            }
            else
            {
                EpochHerbivores();
                EpochCarnivores();
            }
        }

        private void EpochSpeciesAgentsHerbivores()
        {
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

                if (h.hasEaten)
                    f += 20000f;

                if (h.lives > 0)
                    f += 25f;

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
                    h.stateBrain.fitness = h.stateBrain.fitnessReward = 0f; h.stateBrain.fitnessMultiplier = 1f;
                    h.moveFoodBrain.fitness = h.moveFoodBrain.fitnessReward = 0f; h.moveFoodBrain.fitnessMultiplier = 1f;
                    h.eatBrain.fitness = h.eatBrain.fitnessReward = 0f; h.eatBrain.fitnessMultiplier = 1f;
                    h.moveToEscapeBrain.fitness = h.moveToEscapeBrain.fitnessReward = 0f; h.moveToEscapeBrain.fitnessMultiplier = 1f;
                }
            }

            survivingHerbs = survivorIndices.Count;
            averageHerbFitness = herbivores.Count < 1 ? 0f : totalFitness / herbivores.Count;

            if (ShouldGrowTopology(herbStateBrainData, averageHerbFitness,
                ref bestHerbAverageFitness) &&TryGrowBrainCollection(herbMoveBrain, 0))
            {
                RebuildHerbivoreAgentGenomes(agents);
                herbStateBrainData.generationStalled = 0;
            }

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

            foreach (var e in AIentities)
            {
                ECSManager.GetComponent<InputLayerComponent>(e.Key).layer = e.Value.GetInputLayer();
                ECSManager.GetComponent<HiddenLayerComponent>(e.Key).hiddenLayers = e.Value.GetHiddenLayers();
                ECSManager.GetComponent<OutputLayerComponent>(e.Key).layer = e.Value.GetOutputLayer();
            }
        }

        private void EpochSpeciesAgentsCarnivores()
        {
            List<AgentGenome> agents = new List<AgentGenome>(carnivores.Count);
            int survivorCount = 0;
            float totalFitness = 0f;

            for (int i = 0; i < carnivores.Count; i++)
            {
                var c = carnivores[i];
                c.ApplyFitness();

                float fitness = c.stateBrain.fitness;
                fitness += c.killsCount * CarnivoreKillFitnessBonus;
                fitness += c.eatenCount * CarnivoreEatFitnessBonus;

                // Bonuses: kills and eatenCount
                if (c.hasEaten || c.eatenCount > 0) survivorCount++;

                totalFitness += fitness;

                var flat = AgentGenome.ConcatWeights(c.stateBrain, c.moveBrain, c.eatBrain);
                var ag = new AgentGenome(AgentGenome.Species.Carnivore, i, flat);
                ag.Segments.AddRange(AgentGenome.DescribeSegments(c.stateBrain, c.moveBrain, c.eatBrain));
                ag.Fitness = fitness;
                ag.Compound.fitness = fitness;
                agents.Add(ag);

                if (!(c.hasEaten || c.eatenCount > 0))
                {
                    c.moveBrain.fitness = c.moveBrain.fitnessReward = 0f; c.moveBrain.fitnessMultiplier = 1f;
                    c.eatBrain.fitness = c.eatBrain.fitnessReward = 0f; c.eatBrain.fitnessMultiplier = 1f;
                    c.stateBrain.fitness = c.stateBrain.fitnessReward = 0f; c.stateBrain.fitnessMultiplier = 1f;
                }
            }

            averageCarnFitness = carnivores.Count == 0 ? 0f : totalFitness / carnivores.Count;

            if (ShouldGrowTopology(carnStateBrainData, averageCarnFitness,
                ref bestCarnAverageFitness) &&TryGrowBrainCollection(carnMoveBrain, 0))
            {
                RebuildCarnivoreAgentGenomes(agents);
                carnStateBrainData.generationStalled = 0;
            }
            bool extinct = (survivorCount <= 1);

            var nd = carnStateBrainData;
            int elite = nd != null ? nd.eliteCount : 6;
            float mutChance = nd != null ? nd.mutationChance : 0.1f;
            float mutRate = nd != null ? nd.mutationRate : 0.5f;
            if (extinct)
            {
                //SaveContigencyData(currentGeneration);
                mutChance = Math.Min(1f, mutChance * 2f + 0.1f);
                mutRate = Math.Min(1f, mutRate * 2f + 0.1f);
            }

            GeneticAlgorithm ga = new GeneticAlgorithm(elite, mutChance, mutRate);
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

            foreach (var e in AIentities)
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
                //SaveSimulationData(finishedGeneration);
            }

            currentGeneration++;
            currentTurn = 0;

            RecreateNaturalResources();

            System.Numerics.Vector2 dimensions = graph.GetGraphDimensions();
            int worldWidth = Math.Max(1, (int)dimensions.X);
            int worldHeight = Math.Max(1, (int)dimensions.Y);


            int bottomMaxY = Math.Max(0, (int)(worldHeight / 4f) - 1);
            for (int i = 0; i < herbivores.Count; i++)
            {
                Herbivore herb = herbivores[i];
                herb.Reset();

                if (!IsHerbivoreMovementFrozen)
                {
                    MKUtil.Vector2 spawn = RandomizePositionBetween(
                        new MKUtil.Vector2(0, 0),
                        new MKUtil.Vector2(worldWidth - 1, worldHeight - 1));

                    herb.position.x = spawn.x;
                    herb.position.y = spawn.y;
                }
            }


            int topMinY = Math.Max(0, (int)((worldHeight * 3f) / 4f));
            for (int i = 0; i < carnivores.Count; i++)
            {
                Carnivore carn = carnivores[i];
                carn.Reset(); // reset first
                Vector2 spawn = RandomizePositionBetween(new MKUtil.Vector2(0, 0), new MKUtil.Vector2(worldWidth - 1, worldHeight - 1));
                carn.position.x = spawn.x;
                carn.position.y = spawn.y;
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


                if (h.hasEaten || (h.lives > 0)) //|| h.lives > 00&&h.position.y<36&&h.position.y>12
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

            foreach (KeyValuePair<uint, NeuralNetwork> e in AIentities)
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

        void EpochSingle(List<NeuralNetwork> brains, bool exctinct, NeuralData brainData)
        {
            if (brains == null || brains.Count == 0) return;

            if (exctinct)
            {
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

                for (int i = 0; i < brains.Count && i < newGenomes.Length; i++)
                {
                    brains[i].SetWeights(newGenomes[i].genome);
                    if (i < herbivores.Count)
                        herbivores[i].SetBrain(newGenomes[i], brains[i]);
                }
            }
            else
            {
                // Run GA over the entire population so improvements propagate to all agents.
                GeneticAlgorithm ga = (brainData != null)
                    ? new GeneticAlgorithm(brainData.eliteCount, brainData.mutationChance, brainData.mutationRate)
                    : GenAl;

                Genome[] newGenomes = ga.Epoch(GeneticAlgorithm.GetGenomes(brains));
                if (brainData != null) brainData.lastGenome = newGenomes;

                for (int i = 0; i < brains.Count && i < newGenomes.Length; i++)
                {
                    brains[i].SetWeights(newGenomes[i].genome);
                    if (i < herbivores.Count)
                        herbivores[i].SetBrain(newGenomes[i], brains[i]);
                }

                // Do NOT randomize the non-eaters here; let GA offspring replace them.
            }

            foreach (KeyValuePair<uint, NeuralNetwork> e in AIentities)
            {
                ECSManager.GetComponent<InputLayerComponent>(e.Key).layer = e.Value.GetInputLayer();
                ECSManager.GetComponent<HiddenLayerComponent>(e.Key).hiddenLayers = e.Value.GetHiddenLayers();
                ECSManager.GetComponent<OutputLayerComponent>(e.Key).layer = e.Value.GetOutputLayer();
            }
        }

        void EpochSingleCarnivores(List<NeuralNetwork> brains, bool exctinct, NeuralData brainData)
        {
            if (brains == null || brains.Count == 0) return;

            if (exctinct)
            {

                Genome[] prevGenomes = GeneticAlgorithm.GetGenomes(brains);
                if (brainData != null) brainData.lastGenome = prevGenomes;

                //SaveContigencyData(currentGeneration);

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

            foreach (KeyValuePair<uint, NeuralNetwork> e in AIentities)
            {
                ECSManager.GetComponent<InputLayerComponent>(e.Key).layer = e.Value.GetInputLayer();
                ECSManager.GetComponent<HiddenLayerComponent>(e.Key).hiddenLayers = e.Value.GetHiddenLayers();
                ECSManager.GetComponent<OutputLayerComponent>(e.Key).layer = e.Value.GetOutputLayer();
            }
        }
        void CreateEntities()
        {
            System.Numerics.Vector2 dimensions = graph.GetGraphDimensions();
            int worldWidth = Math.Max(1, (int)dimensions.X);
            int worldHeight = Math.Max(1, (int)dimensions.Y);

            CreateNaturalResources();

            int bottomMaxY = Math.Max(0, (int)(worldHeight / 4f) - 1);
            for (int i = 0; i < maxHerbivores; i++)
            {
                Herbivore newHerbivore = new Herbivore(
                    this,
                    graph,
                    herbModel[0].CreateBrain(),
                    herbModel[1].CreateBrain(),
                    herbModel[2].CreateBrain(),
                    herbModel[3].CreateBrain());

                MKUtil.Vector2 spawn = RandomizePositionBetween(
                    new MKUtil.Vector2(0, 0),
                    new MKUtil.Vector2(worldWidth - 1, worldHeight - 1));

                newHerbivore.position.x = spawn.x;
                newHerbivore.position.y = spawn.y;
                herbivores.Add(newHerbivore);

                herbStateBrain.Add(newHerbivore.stateBrain);
                herbMoveBrain.Add(newHerbivore.moveFoodBrain);
                herbEatBrain.Add(newHerbivore.eatBrain);
                herbEscapeBrain.Add(newHerbivore.moveToEscapeBrain);
            }

            int topMinY = Math.Max(0, (int)((worldHeight * 3f) / 4f));
            int topMaxY = Math.Max(0, worldHeight - 1);
            for (int i = 0; i < maxCarnCount; i++)
            {
                Carnivore newCarnivore = new Carnivore(
                    this,
                    graph,
                    carnModel[0].CreateBrain(),
                    carnModel[1].CreateBrain(),
                    carnModel[2].CreateBrain());

                MKUtil.Vector2 spawn = RandomizePositionBetween(
                    new MKUtil.Vector2(0, 0),
                    new MKUtil.Vector2(worldWidth - 1, topMaxY));

                newCarnivore.position.x = spawn.x;
                newCarnivore.position.y = spawn.y;
                carnivores.Add(newCarnivore);

                carnStateBrain.Add(newCarnivore.stateBrain);
                carnMoveBrain.Add(newCarnivore.moveBrain);
                carnEatBrain.Add(newCarnivore.eatBrain);
            }
        }

        private void CreateNaturalResources()
        {
            System.Numerics.Vector2 dimensions = graph.GetGraphDimensions();
            int worldHeight = Math.Max(1, (int)dimensions.Y);

            int minY = worldHeight / 4;
            int maxY = (worldHeight * 3) / 4;
            if (maxY <= minY)
            {
                minY = 0;
                maxY = worldHeight;
            }

            List<MapNode> candidates = new List<MapNode>();

            foreach (MapNode node in graph.nodes)
            {
                if (!node.IsPlains() || node.ResourceNode != null)
                    continue;

                if (trainingOnly)
                {
                    System.Numerics.Vector2 coordinate = node.GetCoordinate();
                    if (coordinate.Y < minY || coordinate.Y > maxY)
                        continue;
                }

                bool hasWorkSpot = false;
                foreach (MapNode neighbor in graph.GetNeighbors(node))
                {
                    if (!neighbor.IsBlocked())
                    {
                        hasWorkSpot = true;
                        break;
                    }
                }

                if (hasWorkSpot)
                    candidates.Add(node);
            }

            for (int i = candidates.Count - 1; i > 0; i--)
            {
                int swapIndex = random.Next(i + 1);
                MapNode temporary = candidates[i];
                candidates[i] = candidates[swapIndex];
                candidates[swapIndex] = temporary;
            }

            int resourceCount = Math.Min(maxWoodNodes, candidates.Count);
            for (int i = 0; i < resourceCount; i++)
            {
                MapNode resourceMapNode = candidates[i];
                List<MapNode> workSpots = new List<MapNode>();

                foreach (MapNode neighbor in graph.GetNeighbors(resourceMapNode))
                {
                    if (!neighbor.IsBlocked())
                        workSpots.Add(neighbor);
                }

                resourceMapNode.ResourceNode = new ResourceNode(
                    ResourceKind.Wood,
                    WoodAmountPerNode,
                    workSpots);
            }

            foreach (MapNode lakeNode in graph.nodes)
            {
                if (!lakeNode.IsLake() || lakeNode.ResourceNode != null)
                    continue;

                List<MapNode> fishingSpots = new List<MapNode>();

                foreach (MapNode neighbor in graph.GetNeighbors(lakeNode))
                {
                    if (!neighbor.IsBlocked())
                        fishingSpots.Add(neighbor);
                }

                lakeNode.ResourceNode = new ResourceNode(
                    ResourceKind.Food,
                    FoodAmountPerLake,
                    fishingSpots);
            }

            List<MapNode> mountainCandidates = new List<MapNode>();
            int existingGoldMineCount = 0;

            foreach (MapNode mountainNode in graph.nodes)
            {
                if (mountainNode.ResourceNode?.Kind == ResourceKind.Gold)
                {
                    existingGoldMineCount++;
                    continue;
                }

                if (!mountainNode.IsMountain() || mountainNode.ResourceNode != null)
                    continue;

                bool hasWorkSpot = false;
                foreach (MapNode neighbor in graph.GetNeighbors(mountainNode))
                {
                    if (!neighbor.IsBlocked())
                    {
                        hasWorkSpot = true;
                        break;
                    }
                }

                if (hasWorkSpot)
                    mountainCandidates.Add(mountainNode);
            }

            for (int i = mountainCandidates.Count - 1; i > 0; i--)
            {
                int swapIndex = random.Next(i + 1);
                MapNode temporary = mountainCandidates[i];
                mountainCandidates[i] = mountainCandidates[swapIndex];
                mountainCandidates[swapIndex] = temporary;
            }

            int remainingGoldMines = Math.Max(0, GoldMineCount - existingGoldMineCount);
            int goldMineCount = Math.Min(remainingGoldMines, mountainCandidates.Count);

            for (int i = 0; i < goldMineCount; i++)
            {
                MapNode mountainNode = mountainCandidates[i];
                List<MapNode> workSpots = new List<MapNode>();

                foreach (MapNode neighbor in graph.GetNeighbors(mountainNode))
                {
                    if (!neighbor.IsBlocked())
                        workSpots.Add(neighbor);
                }

                mountainNode.ResourceNode = new ResourceNode(
                    ResourceKind.Gold,
                    GoldAmountPerNode,
                    workSpots);
            }
        }

        private void RecreateNaturalResources()
        {
            if (!trainingOnly)
                return;

            trainingWoodNodes.Clear();

            int woodNodeCount = 0;
            foreach (MapNode node in graph.nodes)
            {
                ResourceNode resource = node.ResourceNode;
                if (resource != null && resource.Kind == ResourceKind.Wood)
                {
                    node.ResourceNode = null;
                    woodNodeCount++;
                }
            }

            if (woodNodeCount == 0)
                return;

            System.Numerics.Vector2 dimensions = graph.GetGraphDimensions();
            int worldHeight = Math.Max(1, (int)dimensions.Y);
            int minY = worldHeight / 4;
            int maxY = (worldHeight * 3) / 4;

            if (maxY <= minY)
            {
                minY = 0;
                maxY = worldHeight;
            }

            List<MapNode> candidates = new List<MapNode>();
            foreach (MapNode node in graph.nodes)
            {
                if (!node.IsPlains() || node.ResourceNode != null)
                    continue;

                System.Numerics.Vector2 coordinate = node.GetCoordinate();
                if (coordinate.Y < minY || coordinate.Y > maxY)
                    continue;

                candidates.Add(node);
            }

            for (int i = candidates.Count - 1; i > 0; i--)
            {
                int swapIndex = random.Next(i + 1);
                MapNode temporary = candidates[i];
                candidates[i] = candidates[swapIndex];
                candidates[swapIndex] = temporary;
            }

            int placedWoodNodes = 0;
            foreach (MapNode candidate in candidates)
            {
                List<MapNode> workSpots = new List<MapNode>();
                foreach (MapNode neighbor in graph.GetNeighbors(candidate))
                {
                    if (!neighbor.IsBlocked())
                        workSpots.Add(neighbor);
                }

                if (workSpots.Count == 0)
                    continue;

                candidate.ResourceNode = new ResourceNode(
                    ResourceKind.Wood,
                    0,
                    workSpots);

                trainingWoodNodes.Add(candidate);
                placedWoodNodes++;

                if (placedWoodNodes >= woodNodeCount)
                    break;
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

            AIentities.Add(entityID, brain);
        }

        public void SetBrainActive(NeuralNetwork brain, bool active)
        {
            foreach (var kv in AIentities)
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
            foreach (KeyValuePair<uint, NeuralNetwork> entity in AIentities)
            {
                InputComponent inputComponent = ECSManager.GetComponent<InputComponent>(entity.Key);
                inputComponent.inputs = entity.Value.inputs;

            }
        }
        public void UpdateOutputs(float deltaTime)
        {
            foreach (KeyValuePair<uint, NeuralNetwork> entity in AIentities)
            {
                OutputComponent output = ECSManager.GetComponent<OutputComponent>(entity.Key);
                entity.Value.outputs = output.output;
            }

            foreach (Herbivore current in herbivores)
            {
                if (!IsHerbivoreMovementFrozen)
                    current.Update(deltaTime);
            }

            foreach (Carnivore current in carnivores)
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

        // Para randomizar posiciones dentro de un rectangulo definido por dos puntos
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

        public ResourceNode GetNearestWoodResourceNode(MKUtil.Vector2 position)
        {
            ResourceNode nearestResource = null;
            double nearestDistanceSquared = double.MaxValue;

            foreach (MapNode node in graph.nodes)
            {
                ResourceNode resource = node.ResourceNode;
                if (resource == null ||
                    resource.Kind != ResourceKind.Wood ||
                    !resource.IsDepleted)
                {
                    continue;
                }

                System.Numerics.Vector2 coordinate = node.GetCoordinate();
                double deltaX = coordinate.X - position.x;
                double deltaY = coordinate.Y - position.y;
                double distanceSquared = deltaX * deltaX + deltaY * deltaY;

                if (distanceSquared < nearestDistanceSquared)
                {
                    nearestDistanceSquared = distanceSquared;
                    nearestResource = resource;
                }
            }

            return nearestResource;
        }

        public MKUtil.Vector2 GetNearestWoodResourcePosition(MKUtil.Vector2 position)
        {
            MapNode nearestNode = GetNearestWoodResourceMapNode(position);
            if (nearestNode == null)
                return new MKUtil.Vector2(-1, -1);

            System.Numerics.Vector2 coordinate = nearestNode.GetCoordinate();
            return new MKUtil.Vector2((int)coordinate.X, (int)coordinate.Y);
        }

        public ResourceNode GetWoodResourceAtPosition(MKUtil.Vector2 position)
        {
            MapNode node = graph.GetNodeAt(
                new System.Numerics.Vector2(position.x, position.y));

            ResourceNode resource = node?.ResourceNode;
            return resource != null && resource.Kind == ResourceKind.Wood && resource.IsDepleted ? resource : null;
        }

        private MapNode GetNearestWoodResourceMapNode(MKUtil.Vector2 position)
        {
            MapNode nearestNode = null;
            double nearestDistanceSquared = double.MaxValue;

            foreach (MapNode node in graph.nodes)
            {
                ResourceNode resource = node.ResourceNode;
                if (resource == null ||
                    resource.Kind != ResourceKind.Wood ||
                    !resource.IsDepleted)
                {
                    continue;
                }

                System.Numerics.Vector2 coordinate = node.GetCoordinate();
                double deltaX = coordinate.X - position.x;
                double deltaY = coordinate.Y - position.y;
                double distanceSquared = deltaX * deltaX + deltaY * deltaY;

                if (distanceSquared < nearestDistanceSquared)
                {
                    nearestDistanceSquared = distanceSquared;
                    nearestNode = node;
                }
            }

            return nearestNode;
        }

        private void CreateTownCenters()
        {
            TownCenter town1 = new TownCenter(graph.GetNodeAt(new System.Numerics.Vector2(27, 12)), graph);
            TownCenter town2 = new TownCenter(graph.GetNodeAt(new System.Numerics.Vector2(82, 52)), graph);
            TownCenter town3 = new TownCenter(graph.GetNodeAt(new System.Numerics.Vector2(22, 82)), graph);
            townCenters.Add(town1);
            townCenters.Add(town2);
            townCenters.Add(town3);
        }

        private void CreateStartingVillagers()
        {
            ResourceKind[] resourceKinds =
            {
                ResourceKind.Food,
                ResourceKind.Food,
                ResourceKind.Food,
                ResourceKind.Wood,
                ResourceKind.Gold
            };
            int resourceIndex = 0;

            foreach (TownCenter town in townCenters)
            {
                town.CreateStartingPopulation(
                    node => new Villager(node.GetCoordinate(), 8, graph),
                    node => new Caravan(node.GetCoordinate(), 4, graph, ResourceKind.Food),
                    node => new Builder(node.GetCoordinate(), 6, graph)
                    );

                foreach (BaseEntity unit in town.Units)
                {
                    if (unit is Villager villager)
                    {
                        AssignVillagerToResource(villager, resourceKinds[resourceIndex]);
                        resourceIndex = (resourceIndex + 1) % resourceKinds.Length;
                    }
                }
            }
        }
        private bool AssignVillagerToResource(Villager villager, ResourceKind kind)
        {
            Dictionary<VoronoiCoordinate, VoronoiCoordinate> diagram = kind switch
            {
                ResourceKind.Food => foodVoronoi,
                ResourceKind.Gold => goldVoronoi,
                ResourceKind.Wood => woodVoronoi,
                _ => null
            };

            if (diagram == null)
                return false;

            VoronoiCoordinate villagerCoordinate = new VoronoiCoordinate(
                (int)villager.position.X,
                (int)villager.position.Y);

            var attemptedResources = new HashSet<ResourceNode>();

            if (diagram.TryGetValue(villagerCoordinate, out VoronoiCoordinate siteCoordinate))
            {
                MapNode site = graph.GetNodeAt(
                    new System.Numerics.Vector2(siteCoordinate.x, siteCoordinate.y));

                ResourceNode resource = site?.ResourceNode;
                if (resource != null &&
                    resource.Kind == kind &&
                    !resource.IsDepleted)
                {
                    attemptedResources.Add(resource);

                    if (villager.TryAssignResource(resource))
                        return true;
                }
            }
            return false;
        }

        private void TickTownUnits(float deltaTime)
        {
            foreach (TownCenter townCenter in townCenters)
            {
                foreach (BaseEntity unit in townCenter.Units)
                {
                    if (unit is Villager villager)
                        villager.Tick(deltaTime);
                    else if (unit is Builder builder)
                        builder.Tick(deltaTime);
                    else if (unit is Caravan caravan)
                        caravan.Tick();
                }
            }
        }

        private void ComputeVoronoi()
        {
            System.Numerics.Vector2 dimensions = graph.GetGraphDimensions();
            VoronoiCoordinate mapSize = new VoronoiCoordinate((int)dimensions.X, (int)dimensions.Y);

            foodVoronoi = Voronoi.ComputeNearestLookupBruteForce(graph, GetResourceSites(ResourceKind.Food, false), mapSize, true);
            goldVoronoi = Voronoi.ComputeNearestLookupBruteForce(graph, GetResourceSites(ResourceKind.Gold, false), mapSize, true);
            woodVoronoi = Voronoi.ComputeNearestLookupBruteForce(graph, GetResourceSites(ResourceKind.Wood, false), mapSize, true);
            depletedWoodVoronoi = Voronoi.ComputeNearestLookupBruteForce(graph, GetResourceSites(ResourceKind.Wood, true), mapSize, true);

            List<VoronoiCoordinate> refugeSites = townCenters
                .Where(townCenter => townCenter.Location != null)
                .Select(townCenter => ToVoronoiCoordinate(townCenter.Location))
                .Concat(
                    wonders
                        .Where(wonder => wonder != null && wonder.IsComplete)
                        .SelectMany(wonder => wonder.Footprint)
                        .Select(ToVoronoiCoordinate))
                .Distinct()
                .ToList();

            refugeVoronoi = Voronoi.ComputeNearestLookupBruteForce(
                graph,
                refugeSites,
                mapSize,
                true);
        }

        private List<VoronoiCoordinate> GetResourceSites(ResourceKind kind, bool depleted)
        {
            return graph.nodes
                .Where(node =>
                    node.ResourceNode != null &&
                    node.ResourceNode.Kind == kind &&
                    node.ResourceNode.IsDepleted == depleted)
                .Select(ToVoronoiCoordinate)
                .ToList();
        }

        private static VoronoiCoordinate ToVoronoiCoordinate(MapNode node)
        {
            System.Numerics.Vector2 coordinate = node.GetCoordinate();
            return new VoronoiCoordinate((int)coordinate.X, (int)coordinate.Y);
        }

        private void SubscribeToResourceDepletion()
        {
            var subscribedResources = new HashSet<ResourceNode>();

            foreach (MapNode node in graph.nodes)
            {
                ResourceNode resource = node.ResourceNode;
                if (resource != null && subscribedResources.Add(resource))
                    resource.Depleted += HandleResourceDepleted;
            }
        }

        private void HandleResourceDepleted(ResourceNode resource)
        {
            if (resource == null)
                return;

            System.Numerics.Vector2 dimensions = graph.GetGraphDimensions();
            var mapSize = new VoronoiCoordinate((int)dimensions.X, (int)dimensions.Y);

            RecomputeResourceVoronoi(ResourceKind.Food, mapSize);
            RecomputeResourceVoronoi(ResourceKind.Gold, mapSize);
            RecomputeResourceVoronoi(ResourceKind.Wood, mapSize);
        }

        private void RecomputeResourceVoronoi(ResourceKind kind, VoronoiCoordinate mapSize)
        {
            switch (kind)
            {
                case ResourceKind.Food:
                    foodVoronoi = Voronoi.ComputeNearestLookupBruteForce(
                        graph,
                        GetResourceSites(ResourceKind.Food, false),
                        mapSize,
                        true);
                    break;

                case ResourceKind.Gold:
                    goldVoronoi = Voronoi.ComputeNearestLookupBruteForce(
                        graph,
                        GetResourceSites(ResourceKind.Gold, false),
                        mapSize,
                        true);
                    break;

                case ResourceKind.Wood:
                    woodVoronoi = Voronoi.ComputeNearestLookupBruteForce(
                        graph,
                        GetResourceSites(ResourceKind.Wood, false),
                        mapSize,
                        true);
                    depletedWoodVoronoi = Voronoi.ComputeNearestLookupBruteForce(
                        graph,
                        GetResourceSites(ResourceKind.Wood, true),
                        mapSize,
                        true);
                    break;
            }
        }

        private void PlaceWondersForBuilders()
        {
            var occupiedWonderNodes = new HashSet<MapNode>(
                wonders.SelectMany(wonder => wonder.Footprint));
            var claimedWorkSpots = new HashSet<MapNode>();

            foreach (TownCenter townCenter in townCenters)
            {
                Builder builder = null;

                foreach (BaseEntity unit in townCenter.Units)
                {
                    if (unit is Builder townBuilder)
                    {
                        builder = townBuilder;
                        break;
                    }
                }

                if (builder == null)
                    continue;

                MapNode wonderSite = null;
                MapNode workSpot = null;
                double nearestDistanceSquared = double.MaxValue;
                System.Numerics.Vector2 townCoordinate = townCenter.Location.GetCoordinate();

                foreach (MapNode candidate in graph.nodes)
                {
                    if (!candidate.IsPlains() ||
                        candidate.ResourceNode != null ||
                        occupiedWonderNodes.Contains(candidate))
                    {
                        continue;
                    }

                    System.Numerics.Vector2 coordinate = candidate.GetCoordinate();
                    double deltaX = coordinate.X - townCoordinate.X;
                    double deltaY = coordinate.Y - townCoordinate.Y;
                    double distanceSquared = deltaX * deltaX + deltaY * deltaY;

                    if (distanceSquared < 100.0 ||
                        distanceSquared >= nearestDistanceSquared)
                    {
                        continue;
                    }

                    MapNode adjacentWorkSpot = null;

                    foreach (MapNode possibleWorkSpot in graph.nodes)
                    {
                        if (possibleWorkSpot.IsBlocked() ||
                            occupiedWonderNodes.Contains(possibleWorkSpot) ||
                            claimedWorkSpots.Contains(possibleWorkSpot))
                        {
                            continue;
                        }

                        System.Numerics.Vector2 workCoordinate =
                            possibleWorkSpot.GetCoordinate();

                        if (Math.Abs(workCoordinate.X - coordinate.X) +
                            Math.Abs(workCoordinate.Y - coordinate.Y) == 1.0f)
                        {
                            adjacentWorkSpot = possibleWorkSpot;
                            break;
                        }
                    }

                    if (adjacentWorkSpot == null)
                        continue;

                    wonderSite = candidate;
                    workSpot = adjacentWorkSpot;
                    nearestDistanceSquared = distanceSquared;
                }

                if (wonderSite == null)
                    continue;

                Wonder wonder = new Wonder(new[] { wonderSite });
                if (!builder.AssignWonder(wonder, workSpot))
                    continue;

                wonders.Add(wonder);
                occupiedWonderNodes.Add(wonderSite);
                claimedWorkSpots.Add(workSpot);
            }
        }

        public void LoadCarnivoreBrains(List<NeuralNetwork> loadedBrains)
        {
            int expectedCount = carnivores.Count * 3;
            if (loadedBrains.Count != expectedCount)
                throw new ArgumentException(
                    $"Expected {expectedCount} carnivore brains but received {loadedBrains.Count}.",
                    nameof(loadedBrains));
            for (int i = 0; i < carnivores.Count; i++)
            {
                Carnivore carnivore = carnivores[i];
                int brainIndex = i * 3;
                ValidateCompatibleBrain(carnivore.stateBrain, loadedBrains[brainIndex]);
                ValidateCompatibleBrain(carnivore.moveBrain, loadedBrains[brainIndex + 1]);
                ValidateCompatibleBrain(carnivore.eatBrain, loadedBrains[brainIndex + 2]);
            }
            for (int i = 0; i < carnivores.Count; i++)
            {
                Carnivore carnivore = carnivores[i];
                int brainIndex = i * 3;
                ReplaceBrainInEcs(carnivore.stateBrain, loadedBrains[brainIndex]);
                carnivore.stateBrain = loadedBrains[brainIndex];
                ReplaceBrainInEcs(carnivore.moveBrain, loadedBrains[brainIndex + 1]);
                carnivore.moveBrain = loadedBrains[brainIndex + 1];
                ReplaceBrainInEcs(carnivore.eatBrain, loadedBrains[brainIndex + 2]);
                carnivore.eatBrain = loadedBrains[brainIndex + 2];
            }
        }
        public void LoadHerbivoreBrains(List<NeuralNetwork> loadedBrains)
        {
            if (loadedBrains == null)
                throw new ArgumentNullException(nameof(loadedBrains));

            int expectedCount = herbivores.Count * 4;

            if (loadedBrains.Count != expectedCount)
                throw new ArgumentException(
                    $"Expected {expectedCount} herbivore brains but received {loadedBrains.Count}.",
                    nameof(loadedBrains));

            for (int i = 0; i < herbivores.Count; i++)
            {
                Herbivore herbivore = herbivores[i];
                int brainIndex = i * 4;

                ValidateCompatibleBrain(herbivore.stateBrain, loadedBrains[brainIndex]);
                ValidateCompatibleBrain(herbivore.moveFoodBrain, loadedBrains[brainIndex + 1]);
                ValidateCompatibleBrain(herbivore.eatBrain, loadedBrains[brainIndex + 2]);
                ValidateCompatibleBrain(herbivore.moveToEscapeBrain, loadedBrains[brainIndex + 3]);
            }

            for (int i = 0; i < herbivores.Count; i++)
            {
                Herbivore herbivore = herbivores[i];
                int brainIndex = i * 4;

                ReplaceBrainInEcs(herbivore.stateBrain, loadedBrains[brainIndex]);
                herbivore.stateBrain = loadedBrains[brainIndex];

                ReplaceBrainInEcs(herbivore.moveFoodBrain, loadedBrains[brainIndex + 1]);
                herbivore.moveFoodBrain = loadedBrains[brainIndex + 1];

                ReplaceBrainInEcs(herbivore.eatBrain, loadedBrains[brainIndex + 2]);
                herbivore.eatBrain = loadedBrains[brainIndex + 2];

                ReplaceBrainInEcs(herbivore.moveToEscapeBrain, loadedBrains[brainIndex + 3]);
                herbivore.moveToEscapeBrain = loadedBrains[brainIndex + 3];
            }
        }

        private static void ValidateCompatibleBrain(NeuralNetwork currentBrain, NeuralNetwork loadedBrain)
        {
            if (currentBrain == null || loadedBrain == null)
                throw new InvalidDataException("A current or loaded brain is null.");

            if (currentBrain.inputsCount != loadedBrain.inputsCount ||
                currentBrain.layers.Count != loadedBrain.layers.Count)
            {
                throw new InvalidDataException("A loaded brain has an incompatible topology.");
            }

            for (int i = 0; i < currentBrain.layers.Count; i++)
            {
                if (currentBrain.layers[i].InputsCount != loadedBrain.layers[i].InputsCount ||
                    currentBrain.layers[i].NeuronsCount != loadedBrain.layers[i].NeuronsCount)
                {
                    throw new InvalidDataException("A loaded brain has an incompatible layer topology.");
                }
            }
        }

        private void ReplaceBrainInEcs(NeuralNetwork oldBrain, NeuralNetwork newBrain)
        {
            uint entityId = 0;
            bool found = false;

            foreach (KeyValuePair<uint, NeuralNetwork> entry in AIentities)
            {
                if (ReferenceEquals(entry.Value, oldBrain))
                {
                    entityId = entry.Key;
                    found = true;
                    break;
                }
            }

            newBrain.inputs = null;

            ECSManager.GetComponent<InputLayerComponent>(entityId).layer = newBrain.GetInputLayer();
            ECSManager.GetComponent<HiddenLayerComponent>(entityId).hiddenLayers = newBrain.GetHiddenLayers();
            ECSManager.GetComponent<OutputLayerComponent>(entityId).layer = newBrain.GetOutputLayer();

            InputComponent input = ECSManager.GetComponent<InputComponent>(entityId);
            input.inputs = null;
            input.size = newBrain.inputsCount;

            OutputComponent output = ECSManager.GetComponent<OutputComponent>(entityId);
            int outputCount = newBrain.layers[newBrain.layers.Count - 1].NeuronsCount;
            output.output = new float[outputCount];
            newBrain.outputs = output.output;

            ECSManager.GetComponent<BiasComponent>(entityId).bias = newBrain.bias;
            ECSManager.GetComponent<SigmoidComponent>(entityId).sigmoid = newBrain.p;

            AIentities[entityId] = newBrain;
        }

        private static bool ShouldGrowTopology(
    NeuralData data,
    float averageFitness,
    ref float bestAverageFitness)
        {
            if (data == null ||
                float.IsNaN(averageFitness) ||
                float.IsInfinity(averageFitness))
            {
                return false;
            }

            if (float.IsNegativeInfinity(bestAverageFitness))
            {
                bestAverageFitness = averageFitness;
                data.generationStalled = 0;
                return false;
            }

            float improvementThreshold = Math.Max(
                0.01f,
                Math.Abs(bestAverageFitness) * 0.01f);

            if (averageFitness > bestAverageFitness + improvementThreshold)
            {
                bestAverageFitness = averageFitness;
                data.generationStalled = 0;
                return false;
            }

            if (data.generationStalled < data.maxStalledGenerationsUntilEvolve)
                data.generationStalled++;

            return data.generationStalled >= data.maxStalledGenerationsUntilEvolve;
        }

        private static bool TryGrowBrainCollection(
            List<NeuralNetwork> brains,
            int hiddenLayerIndex)
        {
            if (brains == null || brains.Count == 0)
                return false;

            foreach (NeuralNetwork brain in brains)
            {
                if (brain == null || brain.layers == null)
                    return false;

                NeuralNetwork validationCopy = new NeuralNetwork(brain);

                if (!GeneticMutation.TryAddNeuronToHiddenLayer(
                        validationCopy,
                        hiddenLayerIndex))
                {
                    return false;
                }
            }

            foreach (NeuralNetwork brain in brains)
            {
                if (!GeneticMutation.TryAddNeuronToHiddenLayer(
                        brain,
                        hiddenLayerIndex))
                {
                    return false;
                }
            }

            return true;
        }

        private void RebuildHerbivoreAgentGenomes(List<AgentGenome> agents)
        {
            for (int i = 0; i < agents.Count; i++)
            {
                AgentGenome agent = agents[i];
                Herbivore herbivore = herbivores[i];

                Genome genome = new Genome(AgentGenome.ConcatWeights(
                    herbivore.stateBrain,
                    herbivore.moveFoodBrain,
                    herbivore.eatBrain,
                    herbivore.moveToEscapeBrain));

                genome.fitness = agent.Fitness;
                agent.Compound = genome;
                agent.Segments.Clear();
                agent.Segments.AddRange(AgentGenome.DescribeSegments(
                    herbivore.stateBrain,
                    herbivore.moveFoodBrain,
                    herbivore.eatBrain,
                    herbivore.moveToEscapeBrain));
            }
        }

        private void RebuildCarnivoreAgentGenomes(List<AgentGenome> agents)
        {
            for (int i = 0; i < agents.Count; i++)
            {
                AgentGenome agent = agents[i];
                Carnivore carnivore = carnivores[i];

                Genome genome = new Genome(AgentGenome.ConcatWeights(
                    carnivore.stateBrain,
                    carnivore.moveBrain,
                    carnivore.eatBrain));

                genome.fitness = agent.Fitness;
                agent.Compound = genome;
                agent.Segments.Clear();
                agent.Segments.AddRange(AgentGenome.DescribeSegments(
                    carnivore.stateBrain,
                    carnivore.moveBrain,
                    carnivore.eatBrain));
            }
        }
    }
}
