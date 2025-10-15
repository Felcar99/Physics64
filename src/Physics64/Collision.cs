using Godot;
namespace Physics64;

public enum CollisionTypeEnum
{
    Floor,
    Wall,
    Ceiling,
    DynamicFloor,
    DynamicWall,
    DynamicCeiling,
    OutOfBounds,
}
public struct Collision(CollisionTypeEnum collisionType, Vector3 normal)
{
    public CollisionTypeEnum CollisionType = collisionType;
    public Vector3 Normal = normal;
}