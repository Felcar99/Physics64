using Godot;
using Physics64;
using System;

namespace Game;
public partial class Beetle : PhysicsObject
{
    public static PhysicsObject Player { get; set; }
    private Node3D beetleSkin;
    private float walkSpeed = 20f;
    private Vector3 lastMovementDirection;
    private float angleOffset = 0;

    public override void _Ready()
    {
        beetleSkin = GetNode<Node3D>("BeetlebotSkin");

        beetleSkin.Scale = Vector3.One * (CollisionHeight * 1.4f) * Physics.UnitLength;

        SetHitboxVisibility(false);
    }

    public override void _PhysicsProcess(double delta)
    {
        SnapToFloor = true;
        if (!IsOnFloor())
            Velocity.Y -= 4;

        var distanceVector = Player.PhysicsPosition - PhysicsPosition;
        Vector2 planarVel = Vector2.Zero;
        if (Math.Abs(distanceVector.Length()) < 800)
        {
            planarVel = new Vector2
            {
                X = distanceVector.X,
                Y = distanceVector.Z
            };
            planarVel = planarVel.Normalized() * walkSpeed * Math.Abs(Vector3.Up.Dot(FloorNormal));

            Velocity.X = planarVel.X;
            Velocity.Z = planarVel.Y;

            // Animation
            beetleSkin.Call("walk");
        }
        else
        {
            Velocity.X = 0;
            Velocity.Z = 0;
            beetleSkin.Call("idle");
        }

        // Rotate character
        if (planarVel.Length() > 0.1)
        {
            lastMovementDirection = distanceVector.Normalized();
            angleOffset = 0;
        }
        var targetAngle = Vector3.Back.SignedAngleTo(lastMovementDirection, Vector3.Up);
        var prevAngle = beetleSkin.GlobalRotation.Y;
        beetleSkin.GlobalRotation = new(0, Mathf.LerpAngle(prevAngle, targetAngle + angleOffset, 8 * (float)delta), 0);

        if (Input.IsActionJustPressed("toggle_hitbox"))
        {
            SetHitboxVisibility(!VisibleHitbox);
        }
    }
}
