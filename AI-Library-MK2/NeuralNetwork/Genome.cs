using System;
using System.Collections.Generic;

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

        // Sum of non-negative fitness (used by roulette)
        float totalPositiveFitness;

        int eliteCount = 0;
        float mutationChance = 0.0f;
        float mutationRate = 0.0f;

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
                genomes.Add(genome);
            }

            return genomes.ToArray();
        }

        public Genome[] Epoch(Genome[] oldGenomes)
        {
            population.Clear();
            newPopulation.Clear();

            population.AddRange(oldGenomes);
            // Sort descending by fitness (best first)
            population.Sort(HandleComparison);

            // Accumulate only non-negative fitness for selection
            totalPositiveFitness = 0f;
            for (int i = 0; i < population.Count; i++)
                totalPositiveFitness += Math.Max(0f, population[i].fitness);

            SelectElite();

            while (newPopulation.Count < population.Count)
            {
                // If only one slot remains, produce a single child
                int remaining = population.Count - newPopulation.Count;
                if (remaining == 1)
                {
                    Genome mom = RouletteSelection();
                    Genome dad = RouletteSelectionDistinct(mom);
                    Genome child1, child2;
                    Crossover(mom, dad, out child1, out child2);
                    newPopulation.Add(child1);
                }
                else
                {
                    Crossover();
                }
            }

            return newPopulation.ToArray();
        }

        void SelectElite()
        {
            int elites = Math.Max(0, Math.Min(eliteCount, population.Count));
            for (int i = 0; i < elites && newPopulation.Count < population.Count; i++)
            {
                // copy elite genome to avoid unintended aliasing
                var elite = population[i];
                var copy = new Genome((float[])elite.genome.Clone()) { fitness = elite.fitness };
                newPopulation.Add(copy);
            }
        }

        void Crossover()
        {
            Genome mom = RouletteSelection();
            Genome dad = RouletteSelectionDistinct(mom);

            Genome child1;
            Genome child2;

            Crossover(mom, dad, out child1, out child2);

            newPopulation.Add(child1);
            if (newPopulation.Count < population.Count)
                newPopulation.Add(child2);
        }

        // Ensure parents are distinct if possible (to reduce cloning)
        private Genome RouletteSelectionDistinct(Genome other)
        {
            const int maxTries = 8;
            Genome candidate = null;
            for (int i = 0; i < maxTries; i++)
            {
                candidate = RouletteSelection();
                if (!ReferenceEquals(candidate, other))
                    return candidate;
            }
            return candidate ?? RouletteSelection();
        }

        void Crossover(Genome mom, Genome dad, out Genome child1, out Genome child2)
        {
            child1 = new Genome();
            child2 = new Genome();

            int length = mom.genome.Length;
            child1.genome = new float[length];
            child2.genome = new float[length];

            if (length == 0)
                return;

            if (length == 1)
            {
                // Single gene, just mutate/copy
                child1.genome[0] = Mutated(mom.genome[0]);
                child2.genome[0] = Mutated(dad.genome[0]);
                return;
            }

            // pivot in [1, length-1] to avoid cloning a whole parent
            int pivot = rand.Next(1, length);

            for (int i = 0; i < pivot; i++)
            {
                child1.genome[i] = Mutated(mom.genome[i]);
                child2.genome[i] = Mutated(dad.genome[i]);
            }

            for (int i = pivot; i < length; i++)
            {
                child1.genome[i] = Mutated(dad.genome[i]);
                child2.genome[i] = Mutated(mom.genome[i]);
            }
        }

        bool ShouldMutate()
        {
            return rand.NextDouble() < mutationChance;
        }

        // Mutate and clamp to [-1, 1]
        private float Mutated(float value)
        {
            if (ShouldMutate())
            {
                value += NextFloat(-mutationRate, mutationRate);
                if (value > 1f) value = 1f;
                else if (value < -1f) value = -1f;
            }
            return value;
        }

        int HandleComparison(Genome x, Genome y)
        {
            // Descending order
            return y.fitness.CompareTo(x.fitness);
        }

        public Genome RouletteSelection()
        {
            // If all fitness are <= 0, pick uniformly at random
            if (totalPositiveFitness <= 0f)
            {
                return population[rand.Next(population.Count)];
            }

            float rnd = (float)(rand.NextDouble() * totalPositiveFitness);
            float acc = 0f;

            for (int i = 0; i < population.Count; i++)
            {
                acc += Math.Max(0f, population[i].fitness);
                if (acc >= rnd)
                    return population[i];
            }

 
            return population[0];
        }

        // Helper to generate floats in [min, max)
        private float NextFloat(float min, float max)
        {
            return (float)(rand.NextDouble() * (max - min) + min);
        }
    }
}
