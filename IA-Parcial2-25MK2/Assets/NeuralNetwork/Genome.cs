using System;
using System.Collections.Generic;
using System.Text;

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

        public Genome(int genesCount)
        {
            genome = new float[genesCount];
            Random rand = new Random();
            for (int j = 0; j < genesCount; j++)
                genome[j] = (float)(rand.NextDouble() * 2 - 1);

            fitness = 1;
        }
        public Genome()
        {
            fitness = 1;
        }
    }
}
