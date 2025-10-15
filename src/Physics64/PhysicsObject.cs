using System;
using System.Collections.Generic;
using Godot;

namespace Physics64;

[GlobalClass]
public partial class PhysicsObject : Physics64Entity
{
    public Vector3 Velocity;

    private bool IsOnFloorValue { get; set; }

    /// <summary>
    /// Array with IsOnFloorValue results for each quarter step
    /// </summary>
    public bool[] IsOnFloorQuarter { get; private set; } = [false, false, false, false];
    protected Vector3 FloorNormal { get; private set; }
    public bool SnapToFloor;

    [Export]
    public short SnapLength = 100;
    [Export]
    public short CollisionRadius;
    [Export]
    public short CollisionHeight;

    public readonly List<PhysicsObject> ObjectsToIgnore = [];

    // Signals
    public event Action<Collision[]> QuarterStepFinished;
    public event Action<Collision[]> StepFinished;
    public event Action<PhysicsObject> ObjectCollided;

    public override void _EnterTree()
    {
        PhysicsPosition = GlobalPosition / Physics.UnitLength;
        Physics.AddObject(this);
    }

    private readonly List<Collision> quarterCollisions = [];
    private readonly List<Collision> stepCollisions = [];

    /// <summary>
    /// Basic quarter step for objects, Override for custom quarter step
    /// </summary>
    /// <param name="step">current quarter step</param>
    /// <return>Quarter step velocity</return>
    public Vector3S QuarterStep(int step)
    {
        quarterCollisions.Clear();
        if (step == 0)
            stepCollisions.Clear();
        

        Vector3S quadVelocity = new(Velocity / 4);
        Vector3S position = new(PhysicsPosition);

        quadVelocity = Physics.GetObjectCollision(this, quadVelocity);

        (quadVelocity, var wallCol) = Physics.GetWallCollisions(position, quadVelocity, CollisionRadius);
        quarterCollisions.AddRange(wallCol);

        short floorHeight;
        (quadVelocity, floorHeight) = SolveFloorCollisions(position, quadVelocity);
        IsOnFloorQuarter[step] = IsOnFloorValue;

        quadVelocity = SolveCeilCollisions(position, quadVelocity, floorHeight);

        stepCollisions.AddRange(quarterCollisions);
        QuarterStepFinished?.Invoke(quarterCollisions.ToArray());
        if (step == 3)
            StepFinished?.Invoke(stepCollisions.ToArray());

        return quadVelocity;
    }

    protected (Vector3S, short) SolveFloorCollisions(Vector3S position, Vector3S quadVelocity)
    {
        Vector3S result = quadVelocity;
        Vector3S expectedPosition = position + quadVelocity;
        var (height, col) = Physics.GetFloorHeight(expectedPosition, this);
        short snapLength = 0;
        if (SnapToFloor)
            snapLength = SnapLength;

        if (height > short.MinValue)
        {
            if (expectedPosition.Y <= height + snapLength && expectedPosition.Y >= height - Physics.FloorHitbox)
            {
                result.Y = (short)(height - expectedPosition.Y);
                Velocity.Y = 0;
                quarterCollisions.Add(col);
                FloorNormal = col.Normal;
            }
        }
        else
        {
            // Getting OutOfBounds
            result.X = result.Z = 0;
            expectedPosition = position + result;
            (height, var _) = Physics.GetFloorHeight(expectedPosition, this);

            // Floor interaction
            if (expectedPosition.Y <= height + snapLength && expectedPosition.Y >= height - Physics.FloorHitbox)
            {
                result.Y = (short)(height - expectedPosition.Y);
                Velocity.Y = 0;
            }
        }

        IsOnFloorValue = position.Y + result.Y - height <= 15;

        return (result, height);
    }

    protected Vector3S SolveCeilCollisions(Vector3S position, Vector3S quadVelocity, short floorHeight)
    {
        Vector3S result = quadVelocity;
        Vector3S expectedPosition = position + quadVelocity;
        var (height, col) = Physics.GetCeilHeight(expectedPosition, CollisionHeight);

        if (expectedPosition.Y + CollisionHeight > height && height > floorHeight)
        {
            quarterCollisions.Add(col);

            // If is on floor the quarter step gets cancelled
            if (IsOnFloorValue)
                return new(0, 0, 0);

            if (quadVelocity.Y > 0)
            {
                result = new(0, 0, 0);
                Velocity.Y = 0;
            }
            else
            {
                Velocity.X = result.X = 0;
                Velocity.Z = result.Z = 0;
            }
        }
        return result;
    }

    /// <summary>
    /// Returns true if at least one quarter step was on floor
    /// </summary>
    /// <returns></returns>
    public bool IsOnFloor()
        => IsOnFloorQuarter[0] || IsOnFloorQuarter[1] || IsOnFloorQuarter[2] || IsOnFloorQuarter[3];

    // Debug
    protected bool VisibleHitbox { get; private set; }
    public void SetHitboxVisibility(bool value)
    {
        if (value)
        {
            var cylinder = new CylinderMesh
            {
                Height = CollisionHeight * Physics.UnitLength,
                TopRadius = CollisionRadius * Physics.UnitLength,
                BottomRadius = CollisionRadius * Physics.UnitLength
            };

            var material = new StandardMaterial3D
            {
                AlbedoColor = new Color(1, 0, 0, 0.5f),
                Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            };

            if (GetNodeOrNull<CsgMesh3D>("DebugHitbox") is CsgMesh3D mesh)
            {
                mesh.Mesh = cylinder;
                mesh.MaterialOverride = material;
                mesh.Position = Vector3.Up * CollisionHeight / 2 * Physics.UnitLength;
                mesh.Visible = true;
            }
            else
            {
                CsgMesh3D newmesh = new()
                {
                    Mesh = cylinder,
                    MaterialOverride = material,
                    Position = Vector3.Up * CollisionHeight / 2 * Physics.UnitLength
                };
                newmesh.Name = "DebugHitbox";
                AddChild(newmesh);
            }
        }
        else
        {
            if (GetNodeOrNull<CsgMesh3D>("DebugHitbox") is CsgMesh3D mesh)
            {
                mesh.Visible = false;
            }
        }
        VisibleHitbox = value;
    }

    public virtual void RotateModelOnPlatform(float angle) { }

    public void EmitCollisionSignal(PhysicsObject other)
    {
        ObjectCollided?.Invoke(other);
    }

    public void IgnoreCollisionsWith(PhysicsObject obj)
    {
        if (ObjectsToIgnore.Contains(obj))
            return;
        else
            ObjectsToIgnore.Add(obj);
    }
    
    public void StopIgnoringCollisionsWith(PhysicsObject obj)
    {
        ObjectsToIgnore.Remove(obj);
    }
}
