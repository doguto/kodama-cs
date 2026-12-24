using System;
using System.Diagnostics;

// パッケージを Unity なしでコンパイルするための代わり. Kodama が使うものだけ
namespace UnityEngine
{
    public static class Time
    {
        public static double timeAsDouble => Stopwatch.GetTimestamp() / (double)Stopwatch.Frequency;
        public static double unscaledTimeAsDouble => timeAsDouble;
    }

    public struct Vector2
    {
        public float x, y;

        public Vector2(float x, float y)
        {
            this.x = x;
            this.y = y;
        }
    }

    public struct Vector3
    {
        public float x, y, z;

        public Vector3(float x, float y, float z)
        {
            this.x = x;
            this.y = y;
            this.z = z;
        }
    }

    public struct Vector4
    {
        public float x, y, z, w;

        public Vector4(float x, float y, float z, float w)
        {
            this.x = x;
            this.y = y;
            this.z = z;
            this.w = w;
        }
    }

    public struct Quaternion
    {
        public float x, y, z, w;

        public Quaternion(float x, float y, float z, float w)
        {
            this.x = x;
            this.y = y;
            this.z = z;
            this.w = w;
        }
    }

    public struct Color
    {
        public float r, g, b, a;

        public Color(float r, float g, float b, float a)
        {
            this.r = r;
            this.g = g;
            this.b = b;
            this.a = a;
        }
    }

    public class ScriptableObject
    {
    }

    public sealed class SerializeField : Attribute
    {
    }

    public enum RuntimeInitializeLoadType
    {
        SubsystemRegistration,
    }

    public sealed class RuntimeInitializeOnLoadMethodAttribute : Attribute
    {
        public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType loadType)
        {
        }
    }
}

namespace UnityEngine.Assertions
{
    public static class Assert
    {
        [Conditional("UNITY_ASSERTIONS")]
        public static void IsFalse(bool condition)
        {
        }
    }
}
