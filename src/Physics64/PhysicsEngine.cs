using System;
using System.Collections.Generic;
using Godot;

namespace Physics64;

public static class Physics
{
    public const float UnitLength = 0.02f;
    public static bool Running { set; get; } = false;
    public static int Frame { private set; get; } = 0;

    public static event Action PhysicsStarted;
    private static readonly List<PhysicsObject> objects = [];
    private static readonly Dictionary<PhysicsObject, int> objectsOnMovingPlat = [];
    private static readonly List<DynamicGeometry> dynamicGeometries = [];

    private static readonly List<(Triangle, short)> floors = [];
    private static readonly List<Triangle> walls = [];
    private static readonly List<(Triangle, short)> ceilings = [];

    private static readonly List<(Triangle, short)> dynamicFloors = [];
    private static readonly List<Triangle> dynamicWalls = [];
    private static readonly List<(Triangle, short)> dynamicCeilings = [];

    public static void AddObject(PhysicsObject obj)
    {
        objects.Add(obj);
    }

    private static int currentDynIdx = -1;
    public static int AddDynamicGeometry(DynamicGeometry geo)
    {
        dynamicGeometries.Add(geo);
        currentDynIdx += 1;
        return currentDynIdx;
    }

    private static int currentIdx = 0;
    /// <summary>
    /// Adds static triangle geometry to the engine
    /// </summary>
    /// <param name="triangle"></param>
    public static void AddTriangle(Triangle triangle)
    {
        var dotResult = triangle.Normal.Dot(Vector3.Up);
        triangle.Index = currentIdx;

        if (Math.Abs(dotResult) < 0.01)
            walls.Add(triangle);
        else if (dotResult > 0.0)
            floors.Add((triangle, triangle.A.Y));
        else
            ceilings.Add((triangle, triangle.A.Y));

        currentIdx += 1;
    }

    /// <summary>
    /// Adds Dynamic triangle geometry to the engine
    /// </summary>
    /// <param name="triangle"></param>
    public static void AddDynamicTriangle(Triangle triangle, int GeometryIndex)
    {
        var dotResult = triangle.Normal.Dot(Vector3.Up);
        triangle.Index = GeometryIndex;

        if (Math.Abs(dotResult) < 0.01)
            dynamicWalls.Add(triangle);
        else if (dotResult > 0.0)
            dynamicFloors.Add((triangle, triangle.A.Y));
        else
            dynamicCeilings.Add((triangle, triangle.A.Y));
    }

    private static void ClearDynamicTriangles()
    {
        dynamicCeilings.Clear();
        dynamicFloors.Clear();
        dynamicWalls.Clear();
    }

    public static void Start()
    {
        // Floors and ceilinfs are sorted the same way mario 64 sorts them, using the Y 
        // position of the first vertex

        // from top to bottom
        floors.Sort((a, b) =>
        {
            var (aTri, _) = a;
            var (bTri, _) = b;
            var aY = aTri.A.Y;
            var bY = bTri.A.Y;
            return bY.CompareTo(aY);
        });

        // from bottom to top
        ceilings.Sort((a, b) =>
        {
            var (aTri, _) = a;
            var (bTri, _) = b;
            var aY = aTri.A.Y;
            var bY = bTri.A.Y;
            return aY.CompareTo(bY);
        });

        Running = true;
        PhysicsStarted?.Invoke();
    }

    public static void Step()
    {
        if (!Running)
            return;

        for (int i = 0; i < 4; i++)
        {
            objectsOnMovingPlat.Clear();
            // Update dynamic floor triangles
            ClearDynamicTriangles();

            foreach (var geo in dynamicGeometries)
            {

                Vector3S quadVelocity;
                Vector3 quadRotation;
                (quadVelocity, quadRotation) = geo.QuarterStep(i);

                geo.PhysicsPosition += quadVelocity.ToFloat();
                geo.RotateX(quadRotation.X);
                geo.RotateY(quadRotation.Y);
                geo.RotateZ(quadRotation.Z);

                if (i == 3)
                    geo.GlobalPosition = geo.PhysicsPosition * UnitLength;

                geo.PreviousTransform = geo.CurrentTransform;
                geo.CurrentTransform = geo.GlobalTransform.Orthonormalized();
                geo.UpdateTriangleData();
            }

            SortDynamicTriangles();

            foreach (var obj in objects)
            {
                var quadVelocity = obj.QuarterStep(i);
                obj.PhysicsPosition += quadVelocity.ToFloat();

                // Platform displacement
                if (obj.IsOnFloor() && objectsOnMovingPlat.TryGetValue(obj, out int value) && value >= 0)
                {
                    var geo = dynamicGeometries[value];
                    obj.PhysicsPosition += geo.GetDisplacement(obj.PhysicsPosition);

                    if (geo.Traction)
                    {
                        var (_, angle) = geo.QuarterStep(0);
                        obj.RotateModelOnPlatform(angle.Y);
                    }
                }

                if (i == 3)
                    obj.GlobalPosition = obj.PhysicsPosition * UnitLength;
            }
        }

        Frame += 1;
    }

    public static void Reset()
    {
        objects.Clear();
        floors.Clear();
        walls.Clear();
        ceilings.Clear();
        dynamicFloors.Clear();
        dynamicWalls.Clear();
        dynamicCeilings.Clear();

        currentIdx = 0;
        Running = false;
    }
    
    private static void SortDynamicTriangles()
    {
        // from top to bottom
        dynamicFloors.Sort((a, b) =>
        {
            var (aTri, _) = a;
            var (bTri, _) = b;
            var aY = aTri.A.Y;
            var bY = bTri.A.Y;
            return bY.CompareTo(aY);
        });

        // from bottom to top
        dynamicCeilings.Sort((a, b) =>
        {
            var (aTri, _) = a;
            var (bTri, _) = b;
            var aY = aTri.A.Y;
            var bY = bTri.A.Y;
            return aY.CompareTo(bY);
        });        
    }

    #region Floor collisions
    public static readonly float FloorHitbox = 78;

    /// <summary>
    /// Returns the height of the FIRST triangle below given point, this means some triangles will
    /// be partially or completely intangible.
    /// </summary>
    /// <param name="position"></param>
    /// <returns>Height and the expected collision</returns>
    public static (short, Collision) GetFloorHeight(Vector3S position, PhysicsObject obj)
    {
        var (staticHeight, staticNormal, _) = GetFloorHeightFromList(position, floors);
        var (dynamicHeight, dynamicNormal, idx) = GetFloorHeightFromList(position, dynamicFloors);

        if (dynamicHeight < staticHeight)
            return (staticHeight, new(CollisionTypeEnum.Floor, staticNormal));

        objectsOnMovingPlat[obj] = idx;
        return (dynamicHeight, new(CollisionTypeEnum.DynamicFloor, dynamicNormal));
    }

    private static (short, Vector3, int) GetFloorHeightFromList(Vector3S position, List<(Triangle, short)> list)
    {
        int index = -1;
        foreach (var (tri, _) in list)
        {
            // Check if is in bounds
            var x1 = tri.A.X;
            var z1 = tri.A.Z;
            var x2 = tri.B.X;
            var z2 = tri.B.Z;
            var x3 = tri.C.X;
            var z3 = tri.C.Z;

            if ((z1 - position.Z) * (x2 - x1) - (x1 - position.X) * (z2 - z1) < 0)
                continue;

            if ((z2 - position.Z) * (x3 - x2) - (x2 - position.X) * (z3 - z2) < 0)
                continue;

            if ((z3 - position.Z) * (x1 - x3) - (x3 - position.X) * (z1 - z3) < 0)
                continue;

            var height = (short)(-(position.X * tri.Normal.X + tri.Normal.Z * position.Z + tri.OriginOffset) / tri.Normal.Y);

            if (position.Y - (height + -FloorHitbox) < 0.0f)
                continue;

            return (height, tri.Normal, tri.Index);
        }

        return (short.MinValue, Vector3.Zero, index);
    }

    #endregion

    #region Wall collisions
    private static readonly short wallOffset = 60;

    /// <summary>
    /// Gets all walls collisions at given position and velocity 
    /// </summary>
    /// <param name="position"></param>
    /// <param name="quadVelocity"></param>
    /// <param name="obj"></param>
    /// <returns>Remaining velocity after wall push</returns>
    public static (Vector3S, List<Collision>) GetWallCollisions(Vector3S position, Vector3S quadVelocity, short CollisionRadius)
    {
        var collisionList = new List<Collision>();
        var result = quadVelocity;

        position += quadVelocity;
        position.Y += wallOffset;
        var totalCount = walls.Count + dynamicWalls.Count;

        for (int i = 0; i < totalCount; i++)
        {
            Triangle wall;
            if (i < walls.Count)
                wall = walls[i];
            else
                wall = dynamicWalls[i - walls.Count];
            // }
            // foreach (var wall in walls)
            // {
            var (min, max) = wall.GetMinMax();
            if (position.Y < min || position.Y > max)
                continue;

            var distance = wall.Normal.Dot(position.ToFloat() - wall.A.ToFloat());

            var offset = wall.Normal.X * position.X +
                         wall.Normal.Y * position.Y +
                         wall.Normal.Z * position.Z +
                         wall.OriginOffset;

            if (offset < -CollisionRadius || offset > CollisionRadius)
                continue;


            static float Area(Vector2 v1, Vector2 v2, Vector2 v3)
                => v1.X * (v2.Y - v3.Y) + v2.X * (v3.Y - v1.Y) + v3.X * (v1.Y - v2.Y);

            // In M64 Walls pushes you depending on their angle
            if (Math.Abs(wall.Normal.Dot(Vector3.Right)) < 0.5)
            {
                // Wall hitbox is projected to the XY plane
                var a = new Vector2(wall.A.X, wall.A.Y);
                var b = new Vector2(wall.B.X, wall.B.Y);
                var c = new Vector2(wall.C.X, wall.C.Y);
                var p = new Vector2(position.X, position.Y);

                float area1 = Area(p, a, b);
                float area2 = Area(p, b, c);
                float area3 = Area(p, c, a);

                bool hasNeg = (area1 < 0) || (area2 < 0) || (area3 < 0);
                bool hasPos = (area1 > 0) || (area2 > 0) || (area3 > 0);

                if (hasNeg && hasPos)
                    continue;
            }
            else
            {
                // Wall hitbox is projected to the YZ plane
                var a = new Vector2(wall.A.Y, wall.A.Z);
                var b = new Vector2(wall.B.Y, wall.B.Z);
                var c = new Vector2(wall.C.Y, wall.C.Z);
                var p = new Vector2(position.Y, position.Z);

                float area1 = Area(p, a, b);
                float area2 = Area(p, b, c);
                float area3 = Area(p, c, a);

                bool hasNeg = (area1 < 0) || (area2 < 0) || (area3 < 0);
                bool hasPos = (area1 > 0) || (area2 > 0) || (area3 > 0);

                if (hasNeg && hasPos)
                    continue;
            }

            // Apply wall push
            result.X += (short)(wall.Normal.X * (CollisionRadius - distance));
            result.Z += (short)(wall.Normal.Z * (CollisionRadius - distance));

            if (i < walls.Count)
                collisionList.Add(new(CollisionTypeEnum.Wall, wall.Normal));
            else
                collisionList.Add(new(CollisionTypeEnum.DynamicWall, wall.Normal));
        }

        return (result, collisionList);
    }
    #endregion

    #region Ceilings

    /// <summary>
    /// Returns the the height of the ceiling above the given point
    /// </summary>
    /// <param name="position"></param>
    /// <returns>Ceil height and the expected collision</returns>
    public static (short, Collision) GetCeilHeight(Vector3S position, short collisionHeight)
    {
        var (staticHeight, staticNormal) = GetCeilHeightFromList(position, collisionHeight, ceilings);
        var (dynamicHeight, dynamicNormal) = GetCeilHeightFromList(position, collisionHeight, dynamicCeilings);

        if (dynamicHeight < staticHeight)
            return (dynamicHeight, new(CollisionTypeEnum.DynamicCeiling, dynamicNormal));
        else
            return (staticHeight, new(CollisionTypeEnum.DynamicCeiling, staticNormal));
    }

    private static (short, Vector3) GetCeilHeightFromList(Vector3S position, short collisionHeight, List<(Triangle, short)> list)
    {
        foreach (var (tri, _) in list)
        {
            // Check if is in bounds
            var x1 = tri.A.X;
            var z1 = tri.A.Z;
            var x2 = tri.B.X;
            var z2 = tri.B.Z;
            var x3 = tri.C.X;
            var z3 = tri.C.Z;

            if ((z1 - position.Z) * (x2 - x1) - (x1 - position.X) * (z2 - z1) > 0)
                continue;

            if ((z2 - position.Z) * (x3 - x2) - (x2 - position.X) * (z3 - z2) > 0)
                continue;

            if ((z3 - position.Z) * (x1 - x3) - (x3 - position.X) * (z1 - z3) > 0)
                continue;

            var height = (short)(-(position.X * tri.Normal.X + tri.Normal.Z * position.Z + tri.OriginOffset) / tri.Normal.Y);

            if (position.Y - (height - collisionHeight) < 0.0f)
                continue;

            return (height, tri.Normal);
        }

        return (short.MaxValue, Vector3.Zero);
    }
    #endregion
    
    #region Other Objects Collisions

    public static Vector3S GetObjectCollision(PhysicsObject mainObj, Vector3S quadVelocity)
    {
        var result = quadVelocity;
        var position = mainObj.PhysicsPosition + quadVelocity.ToFloat();
        var height = position.Y + mainObj.CollisionHeight;
        foreach (var obj in objects)
        {
            if (obj == mainObj)
                continue;

            if (mainObj.ObjectsToIgnore.Contains(obj))
                continue;

            var minPos = Math.Min(obj.PhysicsPosition.Y, position.Y);
            var maxPos = Math.Max(obj.PhysicsPosition.Y + obj.CollisionHeight, height);

            if (maxPos - minPos > obj.CollisionHeight + mainObj.CollisionHeight)
                continue;

            var distanceVector = obj.PhysicsPosition - mainObj.PhysicsPosition;
            distanceVector.Y = 0;
            var distanceSqrd = distanceVector.LengthSquared();
            var minDistance = obj.CollisionRadius + mainObj.CollisionRadius;
            if (distanceSqrd > Math.Pow(minDistance, 2))
                continue;

            var pushAmount = minDistance - Math.Sqrt(distanceSqrd);
            var push = (obj.PhysicsPosition - mainObj.PhysicsPosition).Normalized() * (float)pushAmount;
            result -= new Vector3S(push);

            mainObj.EmitCollisionSignal(obj);
        }

        return result;
    }
    #endregion
}