using Physics64;
using Godot;

public partial class PhysicsProcess : Node
{
    public override async void _Ready()
    {
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        Physics.Start();
        ProcessPhysicsPriority = 99; // This ensures physics to be solved after every object set their physics steps
    }
    public override void _PhysicsProcess(double delta)
    {
        Physics.Step();
    }
}
