using System;
using Godot;
using Simulation.Virtual;

namespace Simulation.Managers;


public partial class SimulationRunner : Node2D
{
    [Export] private string _saveFile;
    [Export] private string _loadFile;
    private Agent c;
    private MathTrack t;
    public override async void _Ready()
    {
        EvolutionManager em = new(_saveFile);
        em.RaceOver += OnRaceOver;
        em.RunFastTraining(100, 20, 1, _loadFile);
    }

    private void OnRaceOver((Agent, MathTrack) tuple)
    {
        c = tuple.Item1;
        t = tuple.Item2;
        CallDeferred(CanvasItem.MethodName.QueueRedraw);
    }

    public override void _Draw()
    {
        if(t == null || c == null) return;
        foreach (var wall in t.Walls)
        {
            DrawLine(wall.A, wall.B, Colors.Aqua);
        }
        System.Collections.Generic.List<Vector2> list = c.GetPath();
        for (int i = 1; i < list.Count; i++)
        {
            DrawLine(list[i-1], list[i], Colors.Red);
        }
    }

}
