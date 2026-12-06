using Godot;

namespace Simulation.Virtual;


public static class MathGeometry
{
    public static float RaySegmentIntersection(Vector2 r1, Vector2 r2, Vector2 s1, Vector2 s2)
    {
        float denominator = (s2.Y-s1.Y) * (r2.X-r1.X) - (s2.X-s1.X) * (r2.Y-r1.Y);
        if (Mathf.IsZeroApprox(denominator)) return -1f;

        float ua = ((s2.X - s1.X) * (r1.Y - s1.Y) - (s2.Y - s1.Y) * (r1.X - s1.X)) / denominator;
        float ub = ((r2.X - r1.X) * (r1.Y - s1.Y) - (r2.Y - r1.Y) * (r1.X - s1.X)) / denominator;

        if (ua >= 0f && ua <= 1f && ub >= 0f && ub <= 1f)
        {
            Vector2 hitPoint = r1 + ua * (r2 - r1);
            return r1.DistanceTo(hitPoint);
        }

        return -1f;
    }
    public static float SqrRaySegmentIntersection(Vector2 r1, Vector2 r2, Vector2 s1, Vector2 s2)
    {
        float denominator = (s2.Y-s1.Y) * (r2.X-r1.X) - (s2.X-s1.X) * (r2.Y-r1.Y);
        if (Mathf.IsZeroApprox(denominator)) return -1f;

        float ua = ((s2.X - s1.X) * (r1.Y - s1.Y) - (s2.Y - s1.Y) * (r1.X - s1.X)) / denominator;
        float ub = ((r2.X - r1.X) * (r1.Y - s1.Y) - (r2.Y - r1.Y) * (r1.X - s1.X)) / denominator;

        if (ua >= 0f && ua <= 1f && ub >= 0f && ub <= 1f)
        {
            Vector2 hitPoint = r1 + ua * (r2 - r1);
            return r1.DistanceSquaredTo(hitPoint);
        }

        return -1f;
    }

    public static bool BodySegmentIntersection(float r, Vector2 p1, Vector2 p2, Vector2 s1, Vector2 s2)
    {
        LineSegment wall = new(s1, s2);
        LineSegment path = new(p1, p2);

        Vector2[] points = [p1, p2, s1, s2];
        LineSegment[] segments = [wall, wall, path, path];
        float minDst = float.PositiveInfinity;

        for (var i = 0; i < points.Length; i++)
        {
            float dst = PointSegmentProjection(points[i], segments[i]).DistanceSquaredTo(points[i]);
            if(dst < minDst)
            {
                minDst = dst;
            }
        }
        return minDst <= r*r;
    }

    public static Vector2 PointSegmentProjection(Vector2 c, LineSegment s)
    {
        Vector2 u = s.B - s.A;
        Vector2 v = c - s.A;
        float t = u.Dot(v) / u.Dot(u);
        t = Mathf.Clamp(t, 0, 1);
        return s.A + (s.B - s.A) * t;
    }
}
