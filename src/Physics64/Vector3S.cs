using System;
using Godot;

namespace Physics64;

public struct Vector3S: IEquatable<Vector3S>
{
    public short X;
    public short Y;
    public short Z;

    public Vector3S(short X, short Y, short Z)
    {
        this.X = X;
        this.Y = Y;
        this.Z = Z;
    }

    public Vector3S(Vector3 vector3)
    {
        X = (short)vector3.X;
        Y = (short)vector3.Y;
        Z = (short)vector3.Z;
    }

    public readonly short Dot(Vector3S with)
    {
        return (short)(X * with.X + Y * with.Y + Z * with.Z);
    }

    public readonly Vector3S Cross(Vector3S with)
    {
        return new Vector3S((short)(Y * with.Z - Z * with.Y), (short)(Z * with.X - X * with.Z), (short)(X * with.Y - Y * with.X));
    }

    public readonly Vector3 ToFloat()
    {
        return new Vector3(X, Y, Z);
    }

    public readonly short LengthSquared()
    {
        short num = (short)(X * X);
        short num2 = (short)(Y * Y);
        short num3 = (short)(Z * Z);
        return (short)(num + num2 + num3);
    }

    public readonly Vector3 Normalized()
    {
        Vector3 result = this.ToFloat();
        return result.Normalized();
    }

    // Operators

    public static Vector3S operator +(Vector3S left, Vector3S right)
        => new(
        (short)(left.X + right.X),
        (short)(left.Y + right.Y),
        (short)(left.Z + right.Z)
    );

    public static Vector3S operator -(Vector3S left, Vector3S right)
        => new(
        (short)(left.X - right.X),
        (short)(left.Y - right.Y),
        (short)(left.Z - right.Z)
    );

    public static Vector3S operator *(short left, Vector3S right)
        => new(
        (short)(left * right.X),
        (short)(left * right.Y),
        (short)(left * right.Z)
    );

    public static Vector3S operator *(Vector3S left, short right)
        => right * left;

    public static Vector3S operator *(float left, Vector3S right)
        => new(
        (short)(left * right.X),
        (short)(left * right.Y),
        (short)(left * right.Z)
    );

    public static Vector3S operator *(Vector3S left, float right)
        => right * left;
    
    public static Vector3S operator /(float left, Vector3S right)
        => new(
        (short)(left / right.X),
        (short)(left / right.Y),
        (short)(left / right.Z)
    );

    public static Vector3S operator /(Vector3S left, float right)
        => right / left;

    public static bool operator ==(Vector3S left, Vector3S right)
        => (left.X == right.X) && (left.Y == right.Y) && (left.Z == right.Z);
    
    public static bool operator !=(Vector3S left, Vector3S right)
        => !(left == right);

    public override readonly string ToString()
        => $"({X}, {Y}, {Z})";

    public readonly bool Equals(Vector3S other)
        => this == other;

    public override readonly bool Equals(object obj)
        => obj is Vector3S other && this == other;

    public override readonly int GetHashCode()
        => HashCode.Combine(X, Y, Z);
}