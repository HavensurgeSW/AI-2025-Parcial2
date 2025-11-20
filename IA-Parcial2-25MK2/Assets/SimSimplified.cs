using IA_Library_MK2.Entities;
using IA_Library_MK2.Grid;
using IA_Library_MK2.NN;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.ParticleSystem;

public class SimSimplified : MonoBehaviour
{
    MKGrid grid;

    public GameObject herbPrefab;
    public GameObject plantPrefab;

    public int maxHerbCount = 50;
    public int currentHerbCount;

    public float GenerationDuration = 20.0f;
    public int IterationCount = 1;

    public int EliteCount = 4;
    public float MutationChance = 0.10f;
    public float MutationRate = 0.01f;

    public int InputsCount = 4;
    public int HiddenLayers = 1;
    public int OutputsCount = 2;
    public int NeuronsCountPerHL = 2;
    public float Bias = 1f;
    public float P = 0.5f;

    GeneticAlgorithm genAlg;

    List<GameObject> herbPopulation = new List<GameObject>();
    List<HerbivoreView> populationGOs = new List<HerbivoreView>();
    List<Genome> genomes = new List<Genome>();
    List<NeuralNetwork> herbMoveBrains = new List<NeuralNetwork>();

    List<GameObject> plants = new List<GameObject>();

    float accumTime = 0;
    bool isRunning = false;

    public int generation
    {
        get; private set;
    }

    public float bestFitness
    {
        get; private set;
    }

    public float avgFitness
    {
        get; private set;
    }
    public float worstFitness
    {
        get; private set;
    }
    private float getAvgFitness()
    {
        float fitness = 0;
        foreach (Genome g in genomes)
        {
            fitness += g.fitness;
        }

        return fitness / genomes.Count;
    }

    private float getWorstFitness()
    {
        float fitness = float.MaxValue;
        foreach (Genome g in genomes)
        {
            if (fitness > g.fitness)
                fitness = g.fitness;
        }
        return fitness;
    }

    static SimSimplified instance = null;

    public static SimSimplified Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindFirstObjectByType<SimSimplified>();
            }
            return instance;
        }
    }

    void Awake()
    {
        instance = this;
    }
    public void StartSimulation()
    {
        // Create and confiugre the Genetic Algorithm
        genAlg = new GeneticAlgorithm(EliteCount, MutationChance, MutationRate);

        GenerateInitialPopulation();
        CreatePlants();

        isRunning = true;
    }


    private void GenerateInitialPopulation()
    {
        generation = 0;
        currentHerbCount = maxHerbCount;

        DestroyHerbivores();

        for (int i = 0; i < currentHerbCount; i++)
        {
            NeuralNetwork brain = CreateBrain();

            Genome genome = new Genome(brain.totalWeightsCount);

            brain.SetWeights(genome.genome);
            herbMoveBrains.Add(brain);

            genomes.Add(genome);
            populationGOs.Add(CreateHerbivore(genome, brain));
        }

        accumTime = 0.0f;
    }

    void FixedUpdate()
    {
        if (!isRunning)
            return;

        float dt = Time.fixedDeltaTime;

        for (int i = 0; i < Mathf.Clamp((float)(IterationCount / 100.0f) * 50, 1, 50); i++)
        {
            foreach (HerbivoreView h in populationGOs)
            {
                // Get the nearest mine
                MKUtil.Vector2 plant = grid.GetNearestPlant(h.h.position).position;

                // Set the nearest mine to current tank
                h.h.SetNearestPlantPosition(plant);

                // Think!! 
                h.h.Think();

                // Set tank position
               
               // t.transform.position = pos;
            }

            // Check the time to evolve
            accumTime += dt;
            if (accumTime >= GenerationDuration)
            {
                accumTime -= GenerationDuration;
                //Epoch();
                break;
            }
        }
    }


    private NeuralNetwork CreateBrain()
    {
        NeuralNetwork brain = new NeuralNetwork();

        brain.AddFirstNeuronLayer(InputsCount, Bias, P);

        for (int i = 0; i < HiddenLayers; i++)
        {
            brain.AddNeuronLayer(NeuronsCountPerHL, Bias, P);
        }
        brain.AddNeuronLayer(OutputsCount, Bias, P);

        return brain;
    }

    public void PauseSimulation()
    {
        isRunning = !isRunning;
    }

    public void StopSimulation()
    {
        isRunning = false;

        generation = 0;

        DestroyHerbivores();
        DestroyPlants();
    }
    #region HELPERS
    private void DestroyPlants()
    {
        throw new NotImplementedException();
    }

    private void DestroyHerbivores()
    {
        throw new NotImplementedException();
    }
    private HerbivoreView CreateHerbivore(Genome genome, NeuralNetwork brain)
    {
        throw new NotImplementedException();
    }
    private void CreatePlants()
    {
        throw new NotImplementedException();
    }
    #endregion
}


