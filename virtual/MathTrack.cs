using System.Collections.Generic;
using Godot;

namespace Simulation.Virtual;


public record struct LineSegment(Vector2 A, Vector2 B);

public class MathTrack
{
    public List<LineSegment> Walls = [];
    public List<LineSegment> Checkpoints = [];
    public Vector2 StartPos;
    public float StartRot;

    public MathTrack(Curve2D curve, float trackWidth = 150f, int checkpointsRate = 10)
    {
        var backedPoints = curve.GetBakedPoints();
        int count = backedPoints.Length;

        List<Vector2> inner = [];
        List<Vector2> outer = [];

        for (var i = 0; i < count - 1; i++)
        {
            var current = backedPoints[i];
            var next = backedPoints[i+1];
            var forward = (next - current).Normalized();
            Vector2 normal = new(-forward.Y, forward.X);

            Vector2 outPt = current + normal * (trackWidth / 2f);
            Vector2 inPt = current - normal * (trackWidth / 2f);

            outer.Add(outPt);
            inner.Add(inPt);


            if (i % checkpointsRate == 0 && i > 0)
            {
                Checkpoints.Add(new LineSegment(inPt, outPt));
            }
        }

        for (var i = 0; i < outer.Count; i++)
        {
            int nextIdx = (i + 1) % outer.Count;
            Walls.Add(new LineSegment(outer[i], outer[nextIdx]));
            Walls.Add(new LineSegment(inner[i], inner[nextIdx]));
        }

        StartPos = backedPoints[0];
        StartRot = (backedPoints[1] - backedPoints[0]).Angle();
    }
}
