using System;
using System.Collections.Generic;
using Godot;
using Simulation.Data;

namespace Simulation.Virtual;


public class Agent()
{
    private const float RayLength = 200;
    private const float RayRotationSpeed = Mathf.Pi / 0.36f;
    private const float DistanceScanDelay = 1 / 50f;
    public static float DeltaTime { get; set; } = 1 / 60f;

    private class SimulationData(double fitness, float lifetime, float oldRotation, 
        float targetRot, Genome genome, MathTrack track)
    {
        public double Fitness { get; set; } = fitness;
        public float Lifetime { get; set; } = lifetime;
        public MathTrack Track { get; set; } = track;
        public float OldRotation { get; set; } = oldRotation;
        public float TargetRot { get; set; } = targetRot;
        public Genome Genome { get; set; } = genome;
    }

    public event Action<double> SimulationStopped;
    public bool Simulating { get; set; } = false;

    private float _rayAngle = 0;
    private Vector2 _position;
    private float _rotation;
    private Vector2 _velocity;

    private int _nextCheckpointIdx = 0;
    private float _timeSinceCheckpoint = 0;
    private float _timeSinceLap = 0;
    private float _currentSegmentStartDist = 0;

    private readonly List<Vector2> _movePath = [];
    
    public List<Vector2> GetPath() => _movePath;
    public double Simulate(Genome genome, MathTrack track, int maxSteps = 2000)
    {
        _position = track.StartPos;
        _rotation = track.StartRot;
        _velocity = Vector2.Zero;
        _timeSinceLap = 0;
        _nextCheckpointIdx = 0;
        _timeSinceCheckpoint = 0;

        Simulating = true;

        SimulationData data = new(0, 0, _rotation, _rotation, genome, track);
        
        var firstCp = track.Checkpoints[0];
        _currentSegmentStartDist = ((firstCp.A + firstCp.B) / 2).DistanceTo(track.StartPos);
        _movePath.Add(_position);

        for (var i = 0; i < maxSteps; i++)
        {
            if(SimulationStep(i, data)) break;
        }

        Simulating = false;
        SimulationStopped?.Invoke(data.Fitness);
        _movePath.Add(_position);
        return data.Fitness / (track.Checkpoints.Count * ScoringParameters.CheckpointFitness 
                + data.Lifetime * ScoringParameters.SpeedFitness * PhysicsParameters.MaxSpeed);
    }

    private bool SimulationStep(int i, SimulationData data)
    {
        if(!Simulating) return true;
        if(UpdateTimers(data, DeltaTime)) return true;

        var inputs = GetInputs(data.Track, data.OldRotation, DeltaTime);
        var outputs = data.Genome.Brain.FeedForward(inputs);

        float steering = (Mathf.Abs(outputs[1]) - 1/3f) <= 0 ? 0 : (outputs[1] > 0 ? 1 : -1);
        float throttle = (float)(outputs[0] + 1.0) * 0.4f + 0.2f;
        data.TargetRot = (float)outputs[2] * Mathf.Pi / 2;
        _rayAngle = Mathf.RotateToward(_rayAngle, data.TargetRot, RayRotationSpeed * DeltaTime);


        Vector2 oldPos = _position;
        UpdatePhysics(data, throttle, steering, DeltaTime);
        CheckCollisions(data, oldPos, _position);

        data.OldRotation = _rotation;
        if(i % 10 == 0) _movePath.Add(_position);
        return false;
    }

    private bool UpdateTimers(SimulationData data, float delta)
    {
        _timeSinceLap += delta;
        _timeSinceCheckpoint += delta;
        data.Lifetime += delta;

        if(_timeSinceCheckpoint > ScoringParameters.NoCheckpointMaxTime)
        {
            EndSimulation(data, ResultType.Disqualified);
            Simulating = false;
            return true;
        }
        return false;
    }

    private double[] GetInputs(MathTrack track, float oldRotation, float delta)
    {
        Vector2 localForward = Vector2.FromAngle(_rotation);
        float forwardVelocity = _velocity.Dot(localForward);

        float angularVelocity = delta > 0 ? (_rotation - oldRotation) / delta : 0f;

        Vector2 localRight = Vector2.FromAngle(_rotation + Mathf.Pi / 2f);
        float lateralVelocity = _velocity.Dot(localRight); 

        double[] inputs = new double[5];

        float rayAngle = _rotation + _rayAngle;
        Vector2 rayEnd = _position + Vector2.FromAngle(rayAngle) * RayLength;
        float minDist = RayLength;

        foreach (var wall in track.Walls)
        {
            float dist = MathGeometry.RaySegmentIntersection(_position, rayEnd, wall.A, wall.B);
            if (dist >= 0f && dist < minDist)
            {
                minDist = dist;
            }
        }

        inputs[0] = minDist / RayLength;
        inputs[1] = _rayAngle;
        inputs[2] = PhysicsUtil.NormalizeForwardVelocity(forwardVelocity);
        inputs[3] = PhysicsUtil.NormalizeLateralVelocity(lateralVelocity);
        inputs[4] = PhysicsUtil.NormalizeAngularVelocity(angularVelocity);
        return inputs;
    }

    private void UpdatePhysics(SimulationData data, float throttle, float steering, float delta)
    {
        float targetSpeed = throttle * PhysicsParameters.MaxSpeed;
        Vector2 forward = Vector2.FromAngle(_rotation);
        _velocity = _velocity.MoveToward(forward * targetSpeed, delta * PhysicsParameters.Acceleration);

        float currentForwardSpeed = _velocity.Dot(forward);
        float wheelAngleRad = steering * PhysicsParameters.MaxAngularVelocity;
        
        _rotation += currentForwardSpeed * Mathf.Tan(wheelAngleRad) * delta * PhysicsParameters.RotationAcceleration;
        _position += _velocity * delta;

        float forwardSpeed = _velocity.Dot(forward);

        if (forwardSpeed > 0)
        {
            data.Fitness += forwardSpeed * DeltaTime * ScoringParameters.SpeedFitness;
        }
    }

    private void CheckCollisions(SimulationData data, Vector2 oldPos, Vector2 newPos)
    {
        var targetCp = data.Track.Checkpoints[_nextCheckpointIdx];
        foreach (var wall in data.Track.Walls)
        {
            if(MathGeometry.BodySegmentIntersection(PhysicsParameters.Radius, oldPos, newPos, wall.A, wall.B))
            {
                EndSimulation(data, ResultType.WallCrash);
                return;
            } 
        }

        if (MathGeometry.SqrRaySegmentIntersection(oldPos, newPos, targetCp.A, targetCp.B) >= 0f)
        {
            data.Fitness += ScoringParameters.CheckpointFitness;
            _timeSinceCheckpoint = 0f;
            _nextCheckpointIdx++;

            if (_nextCheckpointIdx >= data.Track.Checkpoints.Count)
            {
                _nextCheckpointIdx = 0;
                EndSimulation(data, ResultType.Success);
                return;
            }

            var nextCp = data.Track.Checkpoints[_nextCheckpointIdx];
            _currentSegmentStartDist = ((nextCp.A + nextCp.B) / 2f).DistanceTo(_position);
        }
    }


    private void EndSimulation(SimulationData data, ResultType result)
    {
        var targetCp = data.Track.Checkpoints[_nextCheckpointIdx];
        float currentDist = ((targetCp.A + targetCp.B) / 2).DistanceTo(_position);
        
        float progress = Mathf.Max(0f, 1 - currentDist / _currentSegmentStartDist);
        data.Fitness += progress * ScoringParameters.CheckpointFitness * 0.2;  

        data.Fitness += result switch
        {
            ResultType.Disqualified => -ScoringParameters.DisqualifiedPenalty,
            ResultType.WallCrash => -ScoringParameters.WallCollidePenalty,
            ResultType.Success => ScoringParameters.LapFitness / _timeSinceLap,
            _ => 0,
        };
        Simulating = false;
    }


    private enum ResultType { Success, WallCrash, Disqualified }

    public static class PhysicsUtil
    {
        public static readonly float MaxPossibleAngularVelocity = PhysicsParameters.MaxSpeed * Mathf.Tan(PhysicsParameters.MaxAngularVelocity) * PhysicsParameters.RotationAcceleration;

        public static double NormalizeForwardVelocity(double f) => f / PhysicsParameters.MaxSpeed;  
        public static double NormalizeLateralVelocity(double l) => l / (PhysicsParameters.MaxSpeed * 0.5);  
        public static double NormalizeAngularVelocity(double a) => (a + MaxPossibleAngularVelocity) / 2 / MaxPossibleAngularVelocity;  
    }
    public static class PhysicsParameters
    {
        public const float MaxAngularVelocity = 20 * Mathf.Pi / 180;
        public const float MaxSpeed = 400;
        public const float RotationAcceleration = 0.05f;
        public const float Acceleration = 200;
        public const float Radius = 15;
    }
    private static class ScoringParameters
    {
        public const float NoCheckpointMaxTime = 3.0f;

        public const double LapFitness = 250;
        public const double CheckpointFitness = 50;
        public const double SpeedFitness = 0.000001;

        public const double InvalidCheckpointPenalty = 15;
        public const double DisqualifiedPenalty = 50;
        public const double WallCollidePenalty = 20;
    }
}