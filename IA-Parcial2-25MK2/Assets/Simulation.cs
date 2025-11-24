using System;
using System.Collections.Generic;
using IA_Library_MK2.ECS;
using IA_Library_MK2.Entities;
using IA_Library_MK2.Grid;
using IA_Library_MK2.NN;
using Unity.VisualScripting;
using UnityEngine;

namespace IA_Library_MK2
{
    public class Simulation
    {
        public MKGrid grid;
        GeneticAlgorithm GenAl =  new GeneticAlgorithm(6, 0.1f, 0.5f);
        int maxHerbivores = 30;
        int maxCarnCount = 10;
        int maxPlants = 20;

        int maxTurnsPerGen = 50;
        public int currentGeneration = 1;
        public int currentTurn = 0;

        int totalHerbivores;
        int totalCarnivores;

        public float averageHerbFitness = 0f;
        public float averageCarnFitness = 0f;



        private Dictionary<uint, NeuralNetwork> entities = new Dictionary<uint, NeuralNetwork>();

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

        public Simulation(MKGrid grid, int maxTurns, List<BrainModel> herbModels, List<BrainModel> carnModels = null,
            List < BrainModel > scavModels = null)
        {
            this.grid = grid;
            maxTurnsPerGen = maxTurns;
            this.herbModel = herbModels;
            this.carnModel = carnModels;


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
                // Ensure they are at least non-null to avoid NREs during Epoch — caller should provide proper models.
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
                currentTurn++;
            }
            else
            {
                //Debug.Log("Generation " + currentGeneration + " ended. Surviving Herbivores: " + survivingHerbs + ", Average Herbivore Fitness: " + averageHerbFitness);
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

            EpochHerbivores();
            //EpochCarnivores();
        }


        void NewGeneration()
        {
            currentGeneration++;
            currentTurn = 0;

            RecreatePlants();

            for (int i = 0; i < herbivores.Count; i++)
            {
                Herbivore herb = herbivores[i];

                int clampedX = MKUtil.MKMath.Clamp(i, 0, Math.Max(0, (int)grid.gridSize.x - 1));
                herb.position.x = clampedX;
                herb.position.y = 0;
                herb.Reset();
            }

            for (int i = 0; i < carnivores.Count; i++)
            {
                Carnivore carn = carnivores[i];
                int clampedX = MKUtil.MKMath.Clamp(i, 0, Math.Max(0, (int)grid.gridSize.x - 1));
                carn.position.x = clampedX;
                carn.position.y = grid.gridSize.y - 1;
                carn.Reset();
            }
        }

        private void EpochHerbivores()
        {
            int count = 0;
            float totalFitness = 0f;

            foreach (Herbivore current in herbivores)
            {
                current.ApplyFitness();

                //NO HABILITAR HASTA SABER QUE BUSCAR PLANTAS FUNCIONA
                //if (current.lives > 0 && current.hasEaten)
                //{
                //    count++;
                //}
                //else
                //{ 
                //    // Reset the brain being used for selection (moveFoodBrain)
                //    current.moveFoodBrain.ResetFitness();
                //}
                totalFitness += current.moveFoodBrain.fitness;
            }   

            survivingHerbs = 10; //Cambiar valor a = count cuando se habilite lo de arriba

            bool isGenerationDead = (count <= 1);
            averageHerbFitness = count < 1 ? 0f : totalFitness / herbivores.Count;

            // Epoch only the movement brains (we're training moveFoodBrain only)
            // Do not epoch herbStateBrain if you don't want it in the GA population.
            //EpochSingle(herbStateBrain, isGenerationDead, herbStateBrainData);
            EpochSingle(herbMoveBrain, isGenerationDead, herbMoveBrainData);
            //EpochSingle(herbEatBrain, isGenerationDead, herbEatBrainData);
            //EpochSingle(herbEscapeBrain, isGenerationDead, herbEscapeBrainData);
        }
        private void EpochCarnivores()
        {
            //int count = 0;
            //float totalFitness = 0f;
            //foreach (Carnivore current in carnivores)
            //{
            //    current.ApplyFitness();
    
            //        current.stateBrain.ResetFitness();
            //        current.moveBrain.ResetFitness();
            //        current.eatBrain.ResetFitness();
                
            //    totalFitness += current.moveBrain.fitness;
            //}
        }
        void EpochSingle(List<NeuralNetwork> brains, bool exctinct, NeuralData brainData) {
            Genome[] newGenomes = GenAl.Epoch(GeneticAlgorithm.GetGenomes(brains));
            brainData.lastGenome = newGenomes;            

            for (int i = 0; i < brains.Count; i++)
            {
                brains[i].SetWeights(newGenomes[i].genome);
                herbivores[i].SetBrain(newGenomes[i], brains[i]);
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
            System.Random r = new System.Random();
            int worldWidth = Math.Max(1, (int)(grid.gridSize.x * grid.cellSize));
            int worldHeight = Math.Max(1, (int)(grid.gridSize.y * grid.cellSize));

            // Las plantasestan en el 50% central del mapa en Y (25-75%)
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

            for (int i = 0; i < maxHerbivores; i++)
            {
                Herbivore newHerbivore = new Herbivore(this, grid, herbModel[0].CreateBrain(), herbModel[1].CreateBrain(), herbModel[2].CreateBrain(), herbModel[3].CreateBrain());
                newHerbivore.position.y = 0;
                newHerbivore.position.x = i;
                herbivores.Add(newHerbivore);

                // keep moveFoodBrain in the GA population
                herbStateBrain.Add(newHerbivore.stateBrain);
                herbMoveBrain.Add(newHerbivore.moveFoodBrain);
                herbEatBrain.Add(newHerbivore.eatBrain);
                herbEscapeBrain.Add(newHerbivore.moveToEscapeBrain);
            }

            for (int i = 0; i < maxCarnCount; i++)
            {
                Carnivore newCarnivore = new Carnivore(this, grid, carnModel[0].CreateBrain(), carnModel[1].CreateBrain(), carnModel[2].CreateBrain());
                newCarnivore.position.y = worldHeight - 1;
                newCarnivore.position.x = i;
                carnivores.Add(newCarnivore);

                carnStateBrain.Add(newCarnivore.stateBrain);
                carnMoveBrain.Add(newCarnivore.moveBrain);
                carnEatBrain.Add(newCarnivore.eatBrain);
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

            entities.Add(entityID, brain);
        }

        // NEW: Activate/deactivate a single brain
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

                // Reset plant food so plants are available each generation
                plant.currentFood = plant.maxFood;
            }
        }

        // Remove all existing plants from the grid and add a fresh set of plants.
        private void RecreatePlants()
        {
            if (grid.plants != null && grid.plants.Count > 0)
            {
                // remove from end to avoid modifying collection while iterating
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
    }
}
