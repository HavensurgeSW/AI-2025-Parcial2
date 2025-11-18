using System;
using System.Collections.Generic;
using System.Text;

namespace IA_Library_MK2.NN
{

    public class NeuralData
    {
        public float totalFitness = 0;
        public int eliteCount = 0;
        public float mutationChance = 0.0f;
        public float mutationRate = 0.0f;
        public readonly int maxStalledGenerationsUntilEvolve = 5;
        public NeuralNetwork brainStructure;
        public Genome[] lastGenome = Array.Empty<Genome>();
        public int generationStalled = 0;
        public int generationCount = 0;

        public NeuralData()
        {
            eliteCount = 5;
            mutationChance = 0.2f;
            mutationRate = 0.4f;
        }
    }
}
