using Godot;
using System;

namespace Physics64;

[GlobalClass]
public partial class StaticGeometry : Physics64Entity
{
    [Export]
    MeshInstance3D meshInstance;

    public override void _Ready()
    {
        //AdjustMeshVertices();
        BuildTriangleData();
    }

    private void BuildTriangleData()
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
            Physics.AddTriangle(triangle);
        }
    }

    /// <summary>
    /// Snaps the vertices of the mesh to their real short value inside the engine
    /// </summary>
    private void AdjustMeshVertices()
    {
        if (meshInstance.Mesh is not ArrayMesh mesh)
        {
            GD.PrintErr("Mesh is not an ArrayMesh.");
            return;
        }

        var transform = meshInstance.GlobalTransform;
        var invTransform = transform.AffineInverse();

        var mdt = new MeshDataTool();
        mdt.CreateFromSurface(mesh, 0);

        for (int vertex = 0; vertex < mdt.GetVertexCount(); vertex++)
        {
            var local = mdt.GetVertex(vertex);
            var global = transform * local;

            var shortVec = new Vector3S(global / Physics.UnitLength);

            var globalRestored = shortVec.ToFloat() * Physics.UnitLength;
            var localRestored = invTransform * globalRestored;

            mdt.SetVertex(vertex, localRestored);
            GD.Print($"Local: {local}, short {shortVec}, localRestored {localRestored}, short {new Vector3S(transform * localRestored / Physics.UnitLength)}");
        }

        mesh.ClearSurfaces();
        mdt.CommitToSurface(mesh);
    }
}

public struct Triangle
{
    public Vector3S A, B, C;
    public Vector3 Normal;
    public float OriginOffset;
    public int Index;

    public Triangle(Vector3S a, Vector3S b, Vector3S c, Vector3 normal)
    {
        var triNormal = (b.ToFloat() - a.ToFloat()).Cross(c.ToFloat() - a.ToFloat()).Normalized();
        if (triNormal.Dot(normal) < 0.0f)
            (b, c) = (c, b);

        A = a;
        B = b;
        C = c;

        Normal = normal;
        OriginOffset = -(normal.X * A.X + normal.Y * A.Y + normal.Z * A.Z);
    }

    /// <summary>
    /// Returns (Min, Max) Y value
    /// </summary>
    public readonly (short, short) GetMinMax()
    {
        short min = Math.Min(Math.Min(A.Y, B.Y), C.Y);
        short max = Math.Max(Math.Max(A.Y, B.Y), C.Y);
        return (min, max);
    }

    public override readonly string ToString()
    {
        return $"Triangle: {A} {B} {C}, Normal {Normal}";
    } 
}
