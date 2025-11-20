using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using UnityEngine;

namespace IA_Library_MK2.NN
{
    public class Genome
    {
        public float[] genome;
        public float fitness = 0;

        public Genome(float[] genes)
        {
            this.genome = genes;
            fitness = 1;
        }

        // Shared RNG for genomes too.
        private static readonly System.Random genomeRng = new System.Random();
        private static readonly object genomeRngLock = new object();

        public Genome(int genesCount)
        {
            genome = new float[genesCount];
            lock (genomeRngLock)
            {
                for (int j = 0; j < genesCount; j++)
                    genome[j] = (float)(genomeRng.NextDouble() * 2 - 1);
            }

            fitness = 1;
        }
        public Genome()
        {
            fitness = 1;
        }
    }
    public class GeneticAlgorithm
    {
        List<Genome> population = new List<Genome>();
        List<Genome> newPopulation = new List<Genome>();

        float totalFitness;

        int eliteCount = 0;
        float mutationChance = 0.0f;
        float mutationRate = 0.0f;

        // System.Random instance to remove dependency on UnityEngine.Random
        private readonly System.Random rand = new System.Random();

        public GeneticAlgorithm(int eliteCount, float mutationChance, float mutationRate)
        {
            this.eliteCount = eliteCount;
            this.mutationChance = mutationChance;
            this.mutationRate = mutationRate;
        }

        public Genome[] GetRandomGenomes(int count, int genesCount)
        {
            Genome[] genomes = new Genome[count];

            for (int i = 0; i < count; i++)
            {
                genomes[i] = new Genome(genesCount);
            }

            return genomes;
        }


        public static Genome[] GetGenomes(List<NeuralNetwork> brains)
        {
            List<Genome> genomes = new List<Genome>();
            foreach (var brain in brains)
            {
                Genome genome = new Genome(brain.GetWeights());
                genome.fitness = brain.fitness;
                UnityEngine.Debug.Log("GetGenomes(): " + genome.fitness);
                genomes.Add(genome);
            }

            return genomes.ToArray();
        }

        public Genome[] Epoch(Genome[] oldGenomes)
        {
            totalFitness = 0;

            population.Clear();
            newPopulation.Clear();

            population.AddRange(oldGenomes);
            population.Sort(HandleComparison);

            foreach (Genome g in population)
            {
                totalFitness += g.fitness;
            }
            UnityEngine.Debug.Log("Epoch(Genome[]): " + totalFitness);
            SelectElite();

            while (newPopulation.Count < population.Count)
            {
                Crossover();
            }

            return newPopulation.ToArray();
        }
        

        void SelectElite()
        {
            for (int i = 0; i < eliteCount && newPopulation.Count < population.Count; i++)
            {
                newPopulation.Add(population[i]);
            }
        }

        void Crossover()
        {
            Genome mom = RouletteSelection();
            Genome dad = RouletteSelection();

            Genome child1;
            Genome child2;

            Crossover(mom, dad, out child1, out child2);

            newPopulation.Add(child1);
            newPopulation.Add(child2);
        }

        void Crossover(Genome mom, Genome dad, out Genome child1, out Genome child2)
        {
            child1 = new Genome();
            child2 = new Genome();

            child1.genome = new float[mom.genome.Length];
            child2.genome = new float[mom.genome.Length];

            int pivot = rand.Next(0, mom.genome.Length);

            for (int i = 0; i < pivot; i++)
            {
                child1.genome[i] = mom.genome[i];

                if (ShouldMutate())
                    child1.genome[i] += NextFloat(-mutationRate, mutationRate);

                child2.genome[i] = dad.genome[i];

                if (ShouldMutate())
                    child2.genome[i] += NextFloat(-mutationRate, mutationRate);
            }

            for (int i = pivot; i < mom.genome.Length; i++)
            {
                child2.genome[i] = mom.genome[i];

                if (ShouldMutate())
                    child2.genome[i] += NextFloat(-mutationRate, mutationRate);

                child1.genome[i] = dad.genome[i];

                if (ShouldMutate())
                    child1.genome[i] += NextFloat(-mutationRate, mutationRate);
            }
        }

        bool ShouldMutate()
        {
            return rand.NextDouble() < mutationChance;
        }

        int HandleComparison(Genome x, Genome y)
        {
            // Lo encontre! Era lista ascendente y los Elites pulleaban los peores
            return y.fitness.CompareTo(x.fitness);
        }


        public Genome RouletteSelection()
        {
            float rnd = (float)(rand.NextDouble() * Math.Max(totalFitness, 0f));

            float fitness = 0;

            for (int i = 0; i < population.Count; i++)
            {
                fitness += Math.Max(population[i].fitness, 0f);
                if (fitness >= rnd)
                    return population[i];
            }

            return null;
        }

        // Helper to generate floats in [min, max)
        private float NextFloat(float min, float max)
        {
            return (float)(rand.NextDouble() * (max - min) + min);
        }
    }
}
