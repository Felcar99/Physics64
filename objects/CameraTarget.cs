using System;
using Godot;

namespace Game;
public partial class CameraTarget : Node3D
{
    [Export]
    float CameraSpeed = 2.5f;

    public override void _PhysicsProcess(double delta)
    {
        var horizontalRot = Input.GetAxis("camera_left", "camera_right");
        RotateY(horizontalRot * CameraSpeed * (float)delta);

        var verticalRot = Input.GetAxis("camera_down", "camera_up");
        var newRotation = Rotation;
        newRotation.X = (float)Mathf.Clamp(Rotation.X + verticalRot * CameraSpeed * (float)delta, 0, Math.PI / 3);
        Rotation = newRotation;
    }
}
