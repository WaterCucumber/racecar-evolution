using Godot;
using Simulation.Data;
using Simulation.Util;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Simulation.Virtual;


public class EvolutionManager(string saveFile)
{
    public event Action<(Agent, MathTrack)> RaceOver;
    private readonly string _saveFile = saveFile;

    private float _numPoints = TrackConstants.DefaultNumPoints + 3, 
                _minRadius = TrackConstants.DefaultMinRadius - 100, 
                _maxRadius = TrackConstants.DefaultMaxRadius + 100;
    private double _mutationRate = EvolveConstants.DefaultMutationRate;
    private Genome[] _population;

    public async void RunFastTraining(int populationAmount, int generationsToRun = 100, int trackAmount = 3, string loadFile = "")
    {
        uint nextId = 0;
        _population = PopulationEvolutionist.GetStartGenomes(populationAmount, loadFile, ref nextId);

        int plato = 0;
        await Task.Run(() =>
        {
            for (int gen = 0; gen < generationsToRun; gen++)
            {
                MathTrack[] tracks = new MathTrack[trackAmount];
                for (int t = 0; t < trackAmount; t++)
                {
                    Curve2D curve = TrackGenerator.GenerateTrack(Vector2.Zero, (int)_numPoints, _minRadius, _maxRadius);
                    tracks[t] = new MathTrack(curve, trackWidth: 130f);
                }
                
                MathTrack bestCarTrack = null;
                Agent bestCar = null;
                double bestFitness = 0;
                Parallel.For(0, populationAmount, i =>
                {
                    Agent simCar = new();
                    double totalFitness = 0;

                    foreach (var track in tracks)
                    {
                        var fitness = simCar.Simulate(_population[i], track, maxSteps: 1500);
                        totalFitness += fitness;
                    }

                    _population[i].Fitness = totalFitness / trackAmount;
                    if(_population[i].Fitness > bestFitness)
                    {
                        bestCar = simCar;
                        bestFitness = _population[i].Fitness;
                        bestCarTrack = tracks[0];
                    }
                });

                GD.Print($"Generation {gen,3}");
                RaceOver?.Invoke((bestCar, bestCarTrack));
                EvolvePopulationMath(ref plato, ref nextId);
            }
        });

        GD.Print("Best fitness: " + _population[0].Fitness);
        if(_saveFile != string.Empty) SaveManager.SaveBrain(_population[0].Brain, _saveFile);
    }

    private void EvolvePopulationMath(ref int plato, ref uint nextId)
    {
        _population = [.. _population.OrderByDescending(g => g.Fitness)];
        double best = _population[0].Fitness;
        EpochPass(best > 0.95d, ref plato);
        
        float difficulty = (int)_numPoints * (_maxRadius - _minRadius);
        string msg = $"\tDifficulty: {difficulty}\tPlato {plato,2}\tNext Id {nextId}\t{_mutationRate}\n";
        for (var i = 0; i < 3; i++)
        {
            msg += $"\t\t#{i+1} UID{_population[i].Id,8}\t Fitness  {_population[i].Fitness,8:F8}\n";
        }
        GD.Print(msg);
        
        SaveManager.SaveBrain(_population[0].Brain, _saveFile);
        _population = GenomeEvolutionist.EvolvePopulation(_population, ref nextId, _mutationRate);
    }

    private void EpochPass(bool success, ref int plato)
    {
        int f = success ? 1 : plato > 5 ? -1 : 0;
        _minRadius -= TrackConstants.RadiusRase * f;
        _maxRadius += TrackConstants.RadiusRase * f;
        _numPoints += TrackConstants.NumPointsRase * f;
        _maxRadius = Mathf.Clamp(_maxRadius, TrackConstants.DefaultMaxRadius, TrackConstants.MaximumMaxRadius);
        _minRadius = Mathf.Clamp(_minRadius, TrackConstants.MinimumMinRadius, TrackConstants.DefaultMinRadius);
        _numPoints = Mathf.Clamp(_numPoints, TrackConstants.DefaultNumPoints, TrackConstants.MaximumNumPoints);

        if(success)
        {
            _mutationRate = EvolveConstants.DefaultMutationRate;
            plato = 0;
        }
        else
        {
            _mutationRate = Mathf.Min(EvolveConstants.PlatoMutationRate, _mutationRate + _mutationRate * EvolveConstants.PlatoMutationMultiply);
            plato++;
        }
    }


    private static class GenomeEvolutionist
    {
        public static Genome[] EvolvePopulation(Genome[] population, ref uint nextId, double mutationRate)
        {
            var result = new Genome[population.Length];

            int eliteLength = Mathf.Min(3, population.Length);
            for (var i = 0; i < eliteLength; i++)
            {
                result[i] = population[i].Clone();
            }

            int freshBloodCount = (int)(result.Length * 0.15f);
            int crossoverLimit = result.Length - freshBloodCount;

            for (var i = eliteLength; i < crossoverLimit; i++)
            {
                var p1 = SelectParent(population);
                var p2 = SelectParent(population);
                
                int attempts = 0;
                while (p1.Id == p2.Id && attempts < 5)
                {
                    p2 = SelectParent(population);
                    attempts++;
                }

                var child = p1.BlendCrossover(p2, ref nextId);
                child.Mutate(mutationRate);
                result[i] = child;
            }

            for (var i = crossoverLimit; i < result.Length; i++)
            {
                result[i] = new Genome(ref nextId);
            }

            return result;
        }

        private static Genome SelectParent(Genome[] population, float topParentsPct = 0.2f)
        {
            Genome[] a = new Genome[3];
            int topParents = (int)(population.Length * topParentsPct);

            for (var i = 0; i < a.Length; i++)
            {
                a[i] = population[Random.Shared.Next(topParents)];
            }

            return a.MaxBy(a => a.Fitness);
        }
    }

    private static class EvolveConstants
    {
        public const double DefaultMutationRate = 0.15;
        public const double PlatoMutationMultiply = 0.05;
        public const double PlatoMutationRate = 0.4;
    }
    private static class TrackConstants
    {
        public const float DefaultMinRadius = 400;
        public const float MinimumMinRadius = 200;
        public const float DefaultMaxRadius = 500;
        public const float MaximumMaxRadius = 700;
        public const float DefaultNumPoints = 6;
        public const float MaximumNumPoints = 22;
        public const float RadiusRase = 4f;
        public const float NumPointsRase = 1 / 5f;
    }
}
