using System;
using Godot;

namespace Simulation.Data;


public class Genome
{
    public uint Id { get; private set; }
    public NeuralNetwork Brain { get; private set; }
    public double Fitness { get; set; }


    public Genome()
    {
        Initialize();
    }
    public Genome(ref uint id) : this()
    {
        Id = id;
        id++;
    }
    public Genome(NeuralNetwork neuralNetwork)
    {
        Brain = neuralNetwork;
    } 

    public void Initialize()
    {
        Brain = new(5, 6, 3);
    }

    public Genome Clone()
    {
        return new()
        {
            Id = Id,
            Brain = Brain.Clone()
        };
    }

    public void Mutate(double rate) => Brain.Mutate(rate);

    public Genome BlendCrossover(Genome anotherGen, ref uint newId, double alpha = 0.5)
    {
        Genome child = new(ref newId);

        // Weight input->hidden blend
        BlendMatrix(Brain.Data.WeightsIH, anotherGen.Brain.Data.WeightsIH, child.Brain.Data.WeightsIH, alpha);

        // Weight hidden->output blend
        BlendMatrix(Brain.Data.WeightsHO, anotherGen.Brain.Data.WeightsHO, child.Brain.Data.WeightsHO, alpha);

        // Bias blend
        BlendVector(Brain.Data.BiasH, anotherGen.Brain.Data.BiasH, child.Brain.Data.BiasH, alpha);
        BlendVector(Brain.Data.BiasO, anotherGen.Brain.Data.BiasO, child.Brain.Data.BiasO, alpha);
        return child;
    }


    private static void BlendMatrix(double[][] m1, double[][] m2, double[][] dst, double alpha)
    {
        for (int i = 0; i < m1.Length; i++)
        {
            for (int j = 0; j < m1[i].Length; j++)
            {
                dst[i][j] = GetBlendValue(m1[i][j], m2[i][j], alpha);
            }
        }
    }

    private static void BlendVector(double[] v1, double[] v2, double[] dst, double alpha)
    {
        for (int i = 0; i < v1.Length; i++)
        {
            dst[i] = GetBlendValue(v1[i], v2[i], alpha);
        }
    }

    private static double GetBlendValue(double w1, double w2, double alpha)
    {
        double min = Math.Min(w1, w2);
        double max = Math.Max(w1, w2);
        double range = max - min;

        // Expand range by +/- range * alpha
        double lowerBound = min - range * alpha;
        double upperBound = max + range * alpha;

        return lowerBound + Random.Shared.NextDouble() * (upperBound - lowerBound);
    }
}