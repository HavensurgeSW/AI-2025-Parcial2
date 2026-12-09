using System;
using System.Collections.Generic;
using IA_Library_MK2.Entities;


namespace IA_Library_MK2.Grid
{
   
}

namespace MKUtil {
    public struct Vector2
    {
        public int x;
        public int y;
        public Vector2(int x, int y)
        {
            this.x = x;
            this.y = y;
        }
    }

    public static class MKMath
    {
        public static float Sigmoid(float a, float p)
        {
            return (float)Math.Tanh(a / p);
        }
        public static int Clamp(int value, int min, int max)
        {
            if (value < min)
            {
                value = min;
            }
            else if (value > max)
            {
                value = max;
            }

            return value;
        }

        public static float GetLinearDistanceFrom(Vector2 origin, Vector2 target)
        {
            return (float)Math.Sqrt(Math.Pow(target.x - origin.x, 2) + Math.Pow(target.y - origin.y, 2));
        }
    }


    public class MoveUtil
    {
        public float positiveHalf;
        public float negativeHalf;

        public Vector2 GetDir(float x)
        {
            Vector2 dir = new Vector2();
            if (x > positiveHalf)
            {
                dir = new Vector2(1, 0);
            }
            else if (x < positiveHalf && x > 0)
            {
                dir = new Vector2(-1, 0);
            }
            else if (x < 0 && x < negativeHalf)
            {
                dir = new Vector2(0, 1);
            }
            else if (x < negativeHalf)
            {
                dir = new Vector2(0, -1);
            }
            return dir;
        }
        public Vector2 GetDirOnOutput(int choice) {

            Vector2 dir = new Vector2();
            if (choice == 1)
            {
                dir = new Vector2(1, 0);
            }
            else if (choice == 2)
            {
                dir = new Vector2(-1, 0);
            }
            else if (choice == 3)
            {
                dir = new Vector2(0, 1);
            }
            else if (choice == 4)
            {
                dir = new Vector2(0, -1);
            }
            return dir;
        }
    }

}


namespace MKUtil
{

    public struct Vector2f : IEquatable<Vector2f>
    {
        public float x;
        public float y;

        public static readonly Vector2f Zero = new Vector2f(0f, 0f);

        public Vector2f(float x, float y)
        {
            this.x = x;
            this.y = y;
        }

        public Vector2f(float value) : this(value, value) { }

        public float Magnitude => (float)Math.Sqrt(x * x + y * y);
        public float SqrMagnitude => x * x + y * y;

        public void Normalize()
        {
            float m = Magnitude;
            if (m > 1e-6f)
            {
                x /= m;
                y /= m;
            }
        }

        public Vector2f Normalized
        {
            get
            {
                Vector2f v = this;
                v.Normalize();
                return v;
            }
        }

        public void Set(float nx, float ny)
        {
            x = nx;
            y = ny;
        }

        public static float Distance(Vector2f a, Vector2f b)
        {
            float dx = a.x - b.x;
            float dy = a.y - b.y;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        public static float DistanceSquared(Vector2f a, Vector2f b)
        {
            float dx = a.x - b.x;
            float dy = a.y - b.y;
            return dx * dx + dy * dy;
        }

        public override string ToString() => $"({x:F3},{y:F3})";

        // Arithmetic
        public static Vector2f operator +(Vector2f a, Vector2f b) => new Vector2f(a.x + b.x, a.y + b.y);
        public static Vector2f operator -(Vector2f a, Vector2f b) => new Vector2f(a.x - b.x, a.y - b.y);
        public static Vector2f operator *(Vector2f a, float s) => new Vector2f(a.x * s, a.y * s);
        public static Vector2f operator *(float s, Vector2f a) => new Vector2f(a.x * s, a.y * s);
        public static Vector2f operator /(Vector2f a, float s) => new Vector2f(a.x / s, a.y / s);
        public static Vector2f operator -(Vector2f a) => new Vector2f(-a.x, -a.y);

        // Equality operators (uses small epsilon)
        public static bool operator ==(Vector2f a, Vector2f b) => a.Equals(b, 1e-6f);
        public static bool operator !=(Vector2f a, Vector2f b) => !a.Equals(b, 1e-6f);

        // Conversions to/from integer grid Vector2 (MKUtil.Vector2)
        public static implicit operator Vector2f(Vector2 v) => new Vector2f(v.x, v.y);
        public static explicit operator Vector2(Vector2f v) => new Vector2((int)Math.Round(v.x), (int)Math.Round(v.y));

        // Conversions to/from System.Numerics.Vector2 so existing System.Numerics APIs (Vector2.Normalize, Matrix3x2) work
        public static implicit operator System.Numerics.Vector2(Vector2f v) => new System.Numerics.Vector2(v.x, v.y);
        public static implicit operator Vector2f(System.Numerics.Vector2 v) => new Vector2f(v.X, v.Y);

        // Normalize helpers
        public static Vector2f Normalize(Vector2f v)
        {
            float m = v.Magnitude;
            if (m > 1e-6f) return new Vector2f(v.x / m, v.y / m);
            return Zero;
        }

        // Transform using System.Numerics.Matrix3x2 (rotation/scale/translation)
        public static Vector2f Transform(Vector2f v, System.Numerics.Matrix3x2 m)
        {
            // Matrix3x2 transforms Vector2 as: X' = M11*X + M21*Y + M31 ; Y' = M12*X + M22*Y + M32
            var vx = new System.Numerics.Vector2(v.x, v.y);
            var tv = System.Numerics.Vector2.Transform(vx, m);
            return new Vector2f(tv.X, tv.Y);
        }

        // Equality with optional epsilon
        public bool Equals(Vector2f other, float epsilon)
        {
            return Math.Abs(x - other.x) <= epsilon && Math.Abs(y - other.y) <= epsilon;
        }

        public bool Equals(Vector2f other) => Equals(other, 1e-6f);

        public override bool Equals(object obj)
        {
            return obj is Vector2f other && Equals(other);
        }

        public override int GetHashCode()
        {
            unchecked
            {
                int hash = 17;
                hash = hash * 23 + x.GetHashCode();
                hash = hash * 23 + y.GetHashCode();
                return hash;
            }
        }
    }
}
