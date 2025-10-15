using System;
using Godot;
using Physics64;

namespace Game;

public partial class Sophia : PhysicsObject
{
    public float RunSpeed = 31f;
    public Label3D label3D;
    private Node3D sophiaSkin;
    private Node3D cameraTarget;
    private Vector3 lastMovementDirection;
    private float angleOffset;
    private int jumpFrame;
    public override void _Ready()
    {
        cameraTarget = GetNode<Node3D>("%CameraTarget");
        sophiaSkin = GetNode<Node3D>("SophiaSkin");

        sophiaSkin.Scale = Vector3.One * (CollisionHeight * 0.6f) * Physics.UnitLength;
        cameraTarget.Scale = sophiaSkin.Scale;

        // Display Hitbox
        SetHitboxVisibility(false);

        Beetle.Player = this;

        ObjectCollided += OnObjectCollided;

        label3D = GetNode<Label3D>("Label3D");
        label3D.FontSize = (int)(6 / Physics.UnitLength);
        label3D.Position = Vector3.Up * 360 * Physics.UnitLength;
    }

    public enum State
    {
        Ground,
        Airbone,
    }
    public State currentState = State.Airbone;
    public override void _PhysicsProcess(double delta)
    {
        // Direction
        Vector2 direction;
        direction.X = Input.GetAxis("right", "left");
        direction.Y = Input.GetAxis("down", "up");
        float strength = Math.Clamp(direction.Length(), 0, 1);

        direction.Normalized();

        Vector2 transformedDirection;
        var Direction3D = cameraTarget.GlobalBasis.X * direction.X + cameraTarget.GlobalBasis.Z * direction.Y;
        Direction3D.Y = 0;

        transformedDirection = new(Direction3D.X, Direction3D.Z);
        transformedDirection = transformedDirection.Normalized();
        transformedDirection *= strength;

        switch (currentState)
        {
            case State.Ground:
                GroundStateProcess(transformedDirection);
                break;
            case State.Airbone:
                AirboneStateProcess(transformedDirection);
                break;
        }

        // Rotate character
        if (transformedDirection.Length() > 0.1)
        {
            lastMovementDirection = Direction3D.Normalized();
            angleOffset = 0;
        }
        var targetAngle = Vector3.Back.SignedAngleTo(lastMovementDirection, Vector3.Up);
        var prevAngle = sophiaSkin.GlobalRotation.Y;
        sophiaSkin.GlobalRotation = new(0, Mathf.LerpAngle(prevAngle, targetAngle + angleOffset, 8 * (float)delta), 0);

        if (Input.IsActionPressed("moon_jump"))
        {
            SnapToFloor = false;
            Velocity.Y = 100f;
            currentState = State.Airbone;
        }

        if (Input.IsActionJustPressed("toggle_hitbox"))
        {
            SetHitboxVisibility(!VisibleHitbox);
        }
    }

    private void GroundStateProcess(Vector2 direction)
    {
        SnapToFloor = true;
        var planarVel = direction * RunSpeed * Math.Abs(Vector3.Up.Dot(FloorNormal));
        Velocity = new(planarVel.X, -4f, planarVel.Y);

        if (Input.IsActionJustPressed("jump"))
        {
            SnapToFloor = false;
            Velocity.Y = 42f;
            currentState = State.Airbone;
            jumpFrame = Physics.Frame;
        }
        if (!IsOnFloor())
            currentState = State.Airbone;

        // Animations
        if (direction.Length() > 3.99 / RunSpeed)
            sophiaSkin.Call("move");
        else
            sophiaSkin.Call("idle");
    }

    private void AirboneStateProcess(Vector2 direction)
    {
        SnapToFloor = false;
        var gravity = 4f;

        if (Input.IsActionPressed("jump"))
        {
            if (Physics.Frame - jumpFrame < 7)
                gravity = 0f;
        }
        else
            jumpFrame = 0;

        if (!IsOnFloorQuarter[3])
            Velocity += Vector3.Down * gravity;
        else
        {
            currentState = State.Ground;
            sophiaSkin.Call("idle");
        }

        var planarVel = direction.Normalized() * RunSpeed;
        Velocity = new(planarVel.X, Velocity.Y, planarVel.Y);

        if (Velocity.Y < -400)
            Velocity.Y = -400;

        // Animations
        if (Velocity.Y > 0)
            sophiaSkin.Call("jump");
        else
            sophiaSkin.Call("fall");
    }

    public override void RotateModelOnPlatform(float angle)
    {
        angleOffset += angle;
    }

    private void OnObjectCollided(PhysicsObject obj)
    {
        GD.Print($"{Name} collided with {obj.Name}");
    }

}
