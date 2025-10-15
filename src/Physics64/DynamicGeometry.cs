using Godot;

namespace Physics64;

[GlobalClass]
public partial class DynamicGeometry : Physics64Entity
{
    [Export]
    MeshInstance3D meshInstance;

    [Export]
    public bool Traction = true;
    [Export]
    public Vector3 Velocity;
    [Export]
    public Vector3 RotationVelocity;

    public Transform3D PreviousTransform { get; set; }
    public Transform3D CurrentTransform { get; set; }
    public int GeometryIndex { get; private set; }

    public override void _EnterTree()
    {
        PhysicsPosition = GlobalPosition / Physics.UnitLength;
        GeometryIndex = Physics.AddDynamicGeometry(this);
    }

    /// <summary>
    /// Basic quarter step for objects, Override for custom quarter step
    /// </summary>
    /// <param name="step">current quarter step</param>
    /// <return>(Translational velocity, Rotational velocity)</return>
    public (Vector3S, Vector3) QuarterStep(int step)
    {
        return (new(Velocity / 4), RotationVelocity / 4);
    }

    public void UpdateTriangleData()
    {
        var mesh = (ArrayMesh)meshInstance.Mesh;
        var transform = meshInstance.GlobalTransform;

        var mdt = new MeshDataTool();
        mdt.CreateFromSurface(mesh, 0);

        var arrays = mesh.SurfaceGetArrays(0);

        var vertices = (Vector3[])arrays[(int)Mesh.ArrayType.Vertex];
        var indices = (int[])arrays[(int)Mesh.ArrayType.Index];

        for (int i = 0; i < indices.Length; i += 3)
        {
            int faceIndex = i / 3;
            int ia = indices[i];
            int ib = indices[i + 1];
            int ic = indices[i + 2];

            var a = transform * vertices[ia] / Physics.UnitLength;
            var b = transform * vertices[ib] / Physics.UnitLength;
            var c = transform * vertices[ic] / Physics.UnitLength;

            var faceNormal = (transform.Basis * mdt.GetFaceNormal(faceIndex)).Normalized();

            var triangle = new Triangle(new(a), new(b), new(c), faceNormal);
            Physics.AddDynamicTriangle(triangle, GeometryIndex);
        }
    }

    /// <summary>
    /// Gets the displacement of a point due to platform movement
    /// </summary>
    /// <param name="physicsPosition"></param>
    /// <returns></returns>
    public Vector3 GetDisplacement(Vector3 physicsPosition)
    {
        if (!Traction)
            return Vector3.Zero;
        
        physicsPosition *= Physics.UnitLength;
        var prevOrigin = PreviousTransform.Origin;
        var currOrigin = CurrentTransform.Origin;

        var localPosition = PreviousTransform.AffineInverse().Basis * (physicsPosition - prevOrigin);
        var newPos = currOrigin + CurrentTransform.Basis * localPosition;
        return (newPos - physicsPosition) / Physics.UnitLength;
    }
}