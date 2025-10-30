using System;
using System.Collections.Generic;
using System.Linq;
using System.Collections.Concurrent;
using UnityEngine;

public class Genome
{
    public float[] genome;
    public float fitness = 0;

    public Genome(float[] genes)
    {
        this.genome = genes;
        fitness = 0;
    }

    public Genome(int genesCount)
    {
        genome = new float[genesCount];

        for (int j = 0; j < genesCount; j++)
            genome[j] = UnityEngine.Random.Range(-1.0f, 1.0f);

        fitness = 0;
    }

    public Genome()
    {
        fitness = 0;
    }

}

// Converted to ECS: a Genome component and a GeneticAlgorithm system.
// The old GeneticAlgorithm class has been replaced by an ECSSystem that
// operates over GenomeComponent instances stored on entities.
public class GenomeComponent : ECSComponent
{
    public float[] genome;
    public float fitness = 0f;

    public void Randomize(int genesCount)
    {
        genome = new float[genesCount];
        for (int i = 0; i < genesCount; i++)
            genome[i] = UnityEngine.Random.Range(-1.0f, 1.0f);
        fitness = 0f;
    }

    public GenomeComponent Clone()
    {
        var clone = new GenomeComponent();
        clone.genome = (float[])(this.genome?.Clone() ?? Array.Empty<float>());
        clone.fitness = this.fitness;
        return clone;
    }
}

public class GeneticAlgorithmSystem : ECSSystem
{
    // Configurable parameters (can be changed at runtime)
    public int eliteCount = 0;
    public float mutationChance = 0.0f;
    public float mutationRate = 0.0f;

    // Optional behavior
    public bool autoRun = false; // if true, Run() will call Epoch() every tick

    public override void Initialize()
    {
        // No-op by default. Users can seed the population with SeedPopulation(...)
    }

    public override void Run(float deltaTime)
    {
        if (autoRun)
            Epoch();
    }

    // Create entities with GenomeComponent randomized
    public void SeedPopulation(int populationSize, int genesCount)
    {
        for (int i = 0; i < populationSize; i++)
        {
            uint id = ECSManager.CreateEntity();
            var comp = new GenomeComponent();
            comp.Randomize(genesCount);
            ECSManager.AddComponent<GenomeComponent>(id, comp);
        }
    }

    // Run a single generation: select, crossover, mutate and write results back to components
    public void Epoch()
    {
        var all = ECSManager.GetComponents<GenomeComponent>();
        if (all == null || all.Count == 0)
            return;

        // Snapshot genomes (entityId + component) into a list for deterministic processing
        var list = new List<KeyValuePair<uint, GenomeComponent>>(all);

        // Sort by fitness descending (best first)
        list.Sort((a, b) => b.Value.fitness.CompareTo(a.Value.fitness));

        // Compute total fitness (non-negative)
        float totalFitness = 0f;
        foreach (var kv in list)
            totalFitness += Mathf.Max(kv.Value.fitness, 0f);

        // Prepare new genome arrays (not yet assigned to components)
        var newGenomes = new List<float[]>(list.Count);

        // Select elites (copy top N)
        for (int i = 0; i < eliteCount && newGenomes.Count < list.Count; i++)
        {
            newGenomes.Add((float[])list[i].Value.genome.Clone());
        }

        // Fill remaining with offspring
        while (newGenomes.Count < list.Count)
        {
            var mom = RouletteSelection(list, totalFitness);
            var dad = RouletteSelection(list, totalFitness);

            float[] child1, child2;
            Crossover(mom, dad, out child1, out child2);

            newGenomes.Add(child1);
            if (newGenomes.Count < list.Count)
                newGenomes.Add(child2);
        }

        // Assign new genomes back to the same entities (reset fitness)
        for (int i = 0; i < list.Count; i++)
        {
            uint entityId = list[i].Key;
            var comp = ECSManager.GetComponent<GenomeComponent>(entityId);
            comp.genome = newGenomes[i];
            comp.fitness = 0f;
        }
    }

    // Helper: select a parent genome by roulette-wheel (proportional to fitness)
    GenomeComponent RouletteSelection(List<KeyValuePair<uint, GenomeComponent>> list, float totalFitness)
    {
        // If totalFitness is zero (all non-positive), fall back to uniform random selection
        if (totalFitness <= 0f)
        {
            int idx = UnityEngine.Random.Range(0, list.Count);
            return list[idx].Value;
        }

        float rnd = UnityEngine.Random.Range(0f, totalFitness);
        float fitnessAcc = 0f;
        for (int i = 0; i < list.Count; i++)
        {
            fitnessAcc += Mathf.Max(list[i].Value.fitness, 0f);
            if (fitnessAcc >= rnd)
                return list[i].Value;
        }

        // Fallback
        return list[list.Count - 1].Value;
    }

    // Single-point crossover with mutation applied per gene position
    void Crossover(GenomeComponent mom, GenomeComponent dad, out float[] child1, out float[] child2)
    {
        int length = Mathf.Max(mom.genome?.Length ?? 0, dad.genome?.Length ?? 0);
        child1 = new float[length];
        child2 = new float[length];

        // If one parent has shorter genome, treat missing genes as 0
        float[] momGenes = new float[length];
        float[] dadGenes = new float[length];
        if (mom.genome != null)
            Array.Copy(mom.genome, momGenes, Math.Min(mom.genome.Length, length));
        if (dad.genome != null)
            Array.Copy(dad.genome, dadGenes, Math.Min(dad.genome.Length, length));

        int pivot = UnityEngine.Random.Range(0, length);

        for (int i = 0; i < pivot; i++)
        {
            child1[i] = momGenes[i];
            if (ShouldMutate())
                child1[i] += UnityEngine.Random.Range(-mutationRate, mutationRate);

            child2[i] = dadGenes[i];
            if (ShouldMutate())
                child2[i] += UnityEngine.Random.Range(-mutationRate, mutationRate);
        }

        for (int i = pivot; i < length; i++)
        {
            child2[i] = momGenes[i];
            if (ShouldMutate())
                child2[i] += UnityEngine.Random.Range(-mutationRate, mutationRate);

            child1[i] = dadGenes[i];
            if (ShouldMutate())
                child1[i] += UnityEngine.Random.Range(-mutationRate, mutationRate);
        }
    }

    bool ShouldMutate()
    {
        return UnityEngine.Random.Range(0.0f, 1.0f) < mutationChance;
    }
}
