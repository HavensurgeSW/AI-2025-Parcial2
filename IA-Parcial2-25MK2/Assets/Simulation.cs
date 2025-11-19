using System;
using System.Collections.Generic;
using IA_Library_MK2.ECS;
using IA_Library_MK2.Entities;
using IA_Library_MK2.Grid;
using IA_Library_MK2.NN;

using UnityEngine;

namespace IA_Library_MK2
{
    public class Simulation
    {
        public MKGrid grid;
        int maxHerbivores = 50;

        int maxTurnsPerGen = 50;
        int currentGeneration = 1;
        int currentTurn = 0;

        private Dictionary<uint, NeuralNetwork> entities = new Dictionary<uint, NeuralNetwork>();

        //Herbivore stuff
        public List<Herbivore> herbivores = new List<Herbivore>();
        List<NeuralNetwork> herbMoveBrain = new List<NeuralNetwork>();
        List<NeuralNetwork> herbStateBrain = new List<NeuralNetwork>();
        List<BrainModel> herbModel;
        NeuralData herbStateBrainData;
        NeuralData herbMoveBrainData;
        int survivingHerbs = 0;
        float averageHerbFitness = 0f;

        //Epoch stuff
        List<NeuralData> data = new List<NeuralData>();

        public Simulation(MKGrid grid, int maxTurns, List<BrainModel> herbModels, List<BrainModel> carnNovels = null,
            List < BrainModel > scavModels = null)
        {
            this.grid = grid;
            maxTurnsPerGen = maxTurns;
            this.herbModel = herbModels;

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
                Epoch();
                //NewCreation
            }
        }

        private void Epoch()
        {
            foreach (NeuralData DNA in data) {
                DNA.generationCount = currentGeneration;
            }
            EpochHerbivores();
        }
        private void EpochHerbivores()
        {
            int count = 0;
            float totalFitness = 0f;

            foreach (Herbivore current in herbivores)
            {
                current.ApplyFitness();

                if (current.lives > 0 && current.hasEaten)
                {
                    count++;
                }
                else
                {
                    current.stateBrain.ResetFitness();
                    current.moveFoodBrain.ResetFitness();
                    //current.eatBrain.ResetFitness();
                    //current.moveToEscapeBrain.ResetFitness();
                }

                totalFitness += current.stateBrain.fitness;
            }

            survivingHerbs = count;

            bool isGenerationDead = (count <= 1);
            averageHerbFitness = count < 1 ? 0f : totalFitness / herbivores.Count;

            EpochSingle(herbStateBrain, isGenerationDead, herbStateBrainData);
            EpochSingle(herbMoveBrain, isGenerationDead, herbMoveBrainData);
            //EpochSingle(herbivoreMoveEscapeBrain, isGenerationDead, HeMoveEscapeBrain);
            //EpochSingle(herbivoreEatBrain, isGenerationDead, HeEatBrain);
        }
        void EpochSingle(List<NeuralNetwork> brains, bool exctinct, NeuralData brainData) {
            Genome[] newGenomes = GeneticAlgorithm.Epoch(GetGenomes(brains), brainData, force);
            data.lastGenome = newGenomes;

            for (int i = 0; i < brains.Count; i++)
            {
                brains[i] = new Brain.Brain(data.brainStructure);
                brains[i].SetWeights(newGenomes[i].genome);
            }

        }
        void CreateEntities()
        {
            System.Random r = new System.Random();
            for (int i = 0; i < maxHerbivores*2; i++)
            {
                MKUtil.Vector2 pos = new MKUtil.Vector2();
                pos.x = r.Next(0, (int)grid.gridSize.x * (int)grid.cellSize);
                pos.y = r.Next(0, (int)grid.gridSize.y * (int)grid.cellSize);

                Plant newPlant = new Plant(pos);
                grid.AddPlant(newPlant);
            }

            for (int i = 0; i < maxHerbivores; i++)
            {
                Herbivore newHerbivore = new Herbivore(this, grid, herbModel[0].CreateBrain(), herbModel[1].CreateBrain());
                newHerbivore.position.y = 0;
                newHerbivore.position.x = i;
                herbivores.Add(newHerbivore);

                herbStateBrain.Add(newHerbivore.stateBrain);
                herbMoveBrain.Add(newHerbivore.moveFoodBrain);
            }
        }
        private void CreateECSEntities()
        {
            for (int i = 0; i < maxHerbivores; i++)
            {
                //CreateEntity(herbivores[i].stateBrain);
                CreateEntity(herbivores[i].moveFoodBrain);            
            }
        }
        private void CreateEntity(NeuralNetwork brain)
        {
            uint entityID = ECSManager.CreateEntity();
            ECSManager.AddComponent<InputLayerComponent>(entityID, new InputLayerComponent(brain.GetInputLayer()));
            ECSManager.AddComponent<HiddenLayerComponent>(entityID, new HiddenLayerComponent(brain.GetHiddenLayers()));
            ECSManager.AddComponent<OutputLayerComponent>(entityID, new OutputLayerComponent(brain.GetOutputLayer()));

            ECSManager.AddComponent<OutputComponent>(entityID, new OutputComponent(brain.outputs));
            ECSManager.AddComponent<InputComponent>(entityID, new InputComponent(brain.inputs, brain.inputsCount));

            ECSManager.AddComponent<BiasComponent>(entityID, new BiasComponent(brain.bias));
            ECSManager.AddComponent<SigmoidComponent>(entityID, new SigmoidComponent(brain.p));
            entities.Add(entityID, brain);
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
        }

        public void SettingBrain(float deltaTime)
        {
            foreach (Herbivore current in herbivores)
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
    }
}
