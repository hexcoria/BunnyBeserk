using System;

namespace BunnyBerserk
{
    /// <summary>A point on the ground plane. The rules are engine-free so they can be tested without Unity.</summary>
    public struct Vec2
    {
        public float X, Z;
        public Vec2(float x, float z) { X = x; Z = z; }

        public float Length => (float)Math.Sqrt(X * X + Z * Z);
        public static Vec2 operator +(Vec2 a, Vec2 b) => new Vec2(a.X + b.X, a.Z + b.Z);
        public static Vec2 operator -(Vec2 a, Vec2 b) => new Vec2(a.X - b.X, a.Z - b.Z);
        public static Vec2 operator *(Vec2 a, float s) => new Vec2(a.X * s, a.Z * s);
        public static float Distance(Vec2 a, Vec2 b) => (a - b).Length;

        public Vec2 Normalized
        {
            get { float l = Length; return l > 1e-5f ? new Vec2(X / l, Z / l) : new Vec2(0, 0); }
        }

        /// <summary>Radians, 0 = +Z, growing towards +X (Unity's yaw).</summary>
        public float Heading => (float)Math.Atan2(X, Z);
        public static Vec2 FromHeading(float h) => new Vec2((float)Math.Sin(h), (float)Math.Cos(h));
    }
}
