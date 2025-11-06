using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static UnityEngine.ParticleSystem;
using Model.NeuralNet;

[Serializable]
public class GenomeData
{
    public float[] genes;
    public float fitness;
}

[Serializable]
public class GeneticSaveData
{
    public int version = 1;
    public string saveId;
    public string timestamp;
    public int generation;
    public int genesCount;

    // GA parameters
    public int eliteCount;
    public float mutationChance;
    public float mutationRate;

    // Brain-related metadata (minimal)
    public int outputsCount;
    public float bias;
    public float sigmoidP;

    // Metadata
    public int rngSeed = 0;
    public float bestFitness = 0f;
    public float averageFitness = 0f;

    public List<GenomeData> population = new List<GenomeData>();
}

public static class GeneticSaveLoad
{
    public static void Save(string path, GeneticSaveData data)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        string json = JsonUtility.ToJson(data, true);
        File.WriteAllText(path, json);
    }

    public static GeneticSaveData Load(string path)
    {
        if (!File.Exists(path))
            return null;
        string json = File.ReadAllText(path);
        return JsonUtility.FromJson<GeneticSaveData>(json);
    }

    // Build GeneticSaveData from runtime population (existing)         
    public static GeneticSaveData FromPopulation(
        Genome[] genomes,
        List<NeuralNetwork> brains,
        int generation,
        int eliteCount,
        float mutationChance,
        float mutationRate,
        int outputsCount,
        float bias,
        float sigmoidP)
    {
        GeneticSaveData d = new GeneticSaveData();
        d.saveId = Guid.NewGuid().ToString();
        d.timestamp = DateTime.UtcNow.ToString("o");
        d.generation = generation;
        d.genesCount = genomes.Length > 0 ? genomes[0].genome.Length : 0;
        d.eliteCount = eliteCount;
        d.mutationChance = mutationChance;
        d.mutationRate = mutationRate;

        d.outputsCount = outputsCount;
        d.bias = bias;
        d.sigmoidP = sigmoidP;

        float sum = 0f;
        float best = float.MinValue;

        int count = Math.Min(genomes.Length, brains != null ? brains.Count : genomes.Length);

        for (int i = 0; i < count; i++)
        {
            if (brains != null && brains.Count > i)
            {
                int expected = brains[i].GetTotalWeightsCount();
                if (expected != genomes[i].genome.Length)
                {
                    Debug.LogWarning($"Genome length ({genomes[i].genome.Length}) != brain weight count ({expected}) for index {i}");
                }
            }

            var gd = new GenomeData { genes = genomes[i].genome, fitness = genomes[i].fitness };
            d.population.Add(gd);
            sum += genomes[i].fitness;
            if (genomes[i].fitness > best) best = genomes[i].fitness;
        }

        d.bestFitness = float.IsNegativeInfinity(best) ? 0f : best;
        d.averageFitness = genomes.Length > 0 ? sum / genomes.Length : 0f;
        return d;
    }

    // New: load saved population file and reconstruct Genome[] + NeuralNetwork list using provided topology parameters.
    // Returns true on success. Out params are null on failure.
    public static bool LoadPopulation(
        string path,
        out Genome[] genomesOut,
        out List<NeuralNetwork> brainsOut,
        out GeneticSaveData meta,
        int inputsCount,
        int hiddenLayers,
        int neuronsPerHiddenLayer,
        int outputsCount,
        float bias,
        float sigmoidP)
    {
        genomesOut = null;
        brainsOut = null;
        meta = null;

        GeneticSaveData data = Load(path);
        if (data == null)
        {
            Debug.LogError($"GeneticSaveLoad.LoadPopulation: file not found or invalid: {path}");
            return false;
        }

        meta = data;

        int savedCount = data.population?.Count ?? 0;
        if (savedCount == 0)
        {
            Debug.LogWarning("GeneticSaveLoad.LoadPopulation: no genomes in save.");
            genomesOut = new Genome[0];
            brainsOut = new List<NeuralNetwork>();
            return true;
        }

        genomesOut = new Genome[savedCount];
        brainsOut = new List<NeuralNetwork>(savedCount);

        for (int i = 0; i < savedCount; i++)
        {
            GenomeData gd = data.population[i];
            // create Genome from saved genes and restore fitness
            Genome g = new Genome(gd.genes);
            g.fitness = gd.fitness;
            genomesOut[i] = g;

            // build a brain using provided topology params
            NeuralNetwork brain = new NeuralNetwork();
            brain.AddFirstNeuronLayer(inputsCount, bias, sigmoidP);

            for (int h = 0; h < hiddenLayers; h++)
                brain.AddNeuronLayer(neuronsPerHiddenLayer, bias, sigmoidP);

            brain.AddNeuronLayer(outputsCount, bias, sigmoidP);

            int expected = brain.GetTotalWeightsCount();
            float[] weightsToSet;

            if (g.genome.Length == expected)
            {
                weightsToSet = g.genome;
            }
            else if (g.genome.Length > expected)
            {
                // trim extra weights
                Debug.LogWarning($"Trim genome[{i}] from {g.genome.Length} to expected {expected} weights.");
                weightsToSet = new float[expected];
                Array.Copy(g.genome, 0, weightsToSet, 0, expected);
            }
            else // g.genome.Length < expected
            {
                Debug.LogWarning($"Pad genome[{i}] from {g.genome.Length} to expected {expected} weights (padding zeros).");
                weightsToSet = new float[expected];
                Array.Copy(g.genome, 0, weightsToSet, 0, g.genome.Length);
                for (int k = g.genome.Length; k < expected; k++) weightsToSet[k] = 0f;
            }

            brain.SetWeights(weightsToSet);
            brainsOut.Add(brain);
        }

        return true;
    }
}
