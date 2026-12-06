using Godot;

namespace Simulation.Scenes;


public partial class Agent : Entity
{
    private static readonly float[] _rayAngles = [-0.785f, -0.261f, 0f, 0.261f, 0.785f];
    private static readonly float[] _rayLengths = [50, 100, 200, 100, 50];

    [Export] private Node2D _rayFirePoint;

    private double[] _output;


    protected override void Init()
    {
        _targetSpeed = default;

        // Get first output
        var inputs = GetInputs(0, Rotation);
        _output = _genome.Brain.FeedForward(inputs);
    }

    protected override void MovePhysics(float delta)
    {
        float oldRotation = Rotation;
        float steering = (Mathf.Abs(_output[1]) - 1/3f) <= 0 ? 0 : (_output[1] > 0 ? 1 : -1);
        float throttle = (float)(_output[0] + 1.0) * 0.4f + 0.2f;
        Move((float)delta, throttle, steering);

        var inputs = GetInputs((float)delta, oldRotation);
        _output = _genome.Brain.FeedForward(inputs);
    }


    public override void _Draw()
    {
        for (var r = 0; r < 5; r++)
        {
            float rayAngle = Rotation + _rayAngles[r];
            Vector2 rayEnd = Vector2.FromAngle(rayAngle) * _rayLengths[r];
            
            DrawLine(Vector2.Zero, rayEnd, Modulate * 0.75f);
        }
    }

    /// <returns>[<all rays>, forward, lateral, angular]</returns>
    private double[] GetInputs(float delta, float oldRotation)
    {
        var space = GetWorld2D().DirectSpaceState;

        Vector2 localForward = Vector2.FromAngle(Rotation);
        float forwardVelocity = Velocity.Dot(localForward);

        float angularVelocity = delta > 0 ? (Rotation - oldRotation) / delta : 0f;

        Vector2 localRight = Vector2.FromAngle(Rotation + Mathf.Pi / 2f);
        float lateralVelocity = Velocity.Dot(localRight); 

        double[] inputs = new double[5 + 3];

        // Set rays
        for (var r = 0; r < 5; r++)
        {
            float rayAngle = Rotation + _rayAngles[r];
            Vector2 rayEnd = GlobalPosition + Vector2.FromAngle(rayAngle) * _rayLengths[r];
            float minDist = _rayLengths[r];

            var query = PhysicsRayQueryParameters2D.Create(GlobalPosition, rayEnd);
            query.CollisionMask = 0b01;
            query.Exclude = [GetRid()];
            
            var result = space.IntersectRay(query);
            if(result.Count > 0 && (Vector2)result["position"] is Vector2 pos)
            {
                minDist = GlobalPosition.DistanceTo(pos);
            }
            inputs[r] = minDist / _rayLengths[r];
        }
 
        inputs[5+0] = Virtual.Agent.PhysicsUtil.NormalizeForwardVelocity(forwardVelocity);
        inputs[5+1] = Virtual.Agent.PhysicsUtil.NormalizeLateralVelocity(lateralVelocity);
        inputs[5+2] = Virtual.Agent.PhysicsUtil.NormalizeAngularVelocity(angularVelocity);
        return inputs;
    }
}
