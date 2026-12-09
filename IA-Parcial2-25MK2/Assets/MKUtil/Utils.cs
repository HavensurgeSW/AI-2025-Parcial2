using System;
using System.Diagnostics;
using System.Numerics;

namespace MKFinal.Utils
{
    public static class Utils
    {
        public static Vector2 Vec2(float x, float y) => new Vector2(x, y);
        public struct Vector2Int { public int x, y; public Vector2Int(int x, int y) { this.x = x; this.y = y; } }
    }

    public static class Mathf
    {
        public const float Epsilon = 1e-6f;
        public const float PI = (float)Math.PI;

        public static int Abs(int v) => Math.Abs(v);
        public static float Abs(float v) => Math.Abs(v);
        public static double Abs(double v) => Math.Abs(v);


        public static int Min(int a, int b) => Math.Min(a, b);
        public static float Min(float a, float b) => Math.Min(a, b);
        public static double Min(double a, double b) => Math.Min(a, b);


        public static int Max(int a, int b) => Math.Max(a, b);
        public static float Max(float a, float b) => Math.Max(a, b);
        public static double Max(double a, double b) => Math.Max(a, b);


        public static int Clamp(int value, int min, int max) => Math.Min(Math.Max(value, min), max);
        public static float Clamp(float value, float min, float max) => Math.Min(Math.Max(value, min), max);
        public static double Clamp(double value, double min, double max) => Math.Min(Math.Max(value, min), max);


        public static float Clamp01(float value) => Clamp(value, 0f, 1f);


        public static float Floor(float v) => (float)Math.Floor(v);
        public static float Ceiling(float v) => (float)Math.Ceiling(v);
        public static int FloorToInt(float v) => (int)Math.Floor(v);
        public static int CeilToInt(float v) => (int)Math.Ceiling(v);
        public static int RoundToInt(float v) => (int)Math.Round(v);


        public static int Sign(float v) => Math.Sign(v);
        public static int Sign(int v) => Math.Sign(v);


        public static float Pow(float f, float p) => (float)Math.Pow(f, p);
        public static float Sqrt(float f) => (float)Math.Sqrt(f);

        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static bool Approximately(float a, float b) => Math.Abs(a - b) <= (Epsilon * Math.Max(1f, Math.Max(Math.Abs(a), Math.Abs(b))));
        public static float GetLinearDistanceFrom(Vector2 origin, Vector2 target)
        {
            return (float)Math.Sqrt(Math.Pow(target.X - origin.X, 2) + Math.Pow(target.Y - origin.Y, 2));
        }
    }

    public static class MoveUtil
    {
        public static Vector2 GetDirection(float value) =>
            value switch
            {
                < -0.5f => Utils.Vec2(-1f, 0f),
                < 0f => Utils.Vec2(0f, -1f),
                < 0.5f => Utils.Vec2(0f, 1f),
                _ => Utils.Vec2(1f, 0f)
            };
    }

    public static class Time
    {
        private static readonly Stopwatch sw = Stopwatch.StartNew();
        private static long last = sw.ElapsedTicks;
        public static float deltaTime
        {
            get
            {
                var now = sw.ElapsedTicks;
                var diff = now - last;
                last = now;
                return (float)(diff / (double)Stopwatch.Frequency);
            }
        }
    }
}
