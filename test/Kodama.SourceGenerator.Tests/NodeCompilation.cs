using System;
using System.Collections.Immutable;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using NUnit.Framework;

namespace Kodama.SourceGenerator.Tests
{
    // Runtime のソースとテストのノードを 1 つにコンパイルし、ジェネレータを通して実行する
    static class NodeCompilation
    {
        // UnityEngine の代わり
        const string Stub = @"
namespace UnityEngine
{
    public enum RuntimeInitializeLoadType { SubsystemRegistration }
    public sealed class RuntimeInitializeOnLoadMethodAttribute : System.Attribute { public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType loadType) { } }
    public struct Vector2 { public float x, y; public Vector2(float x, float y) { this.x = x; this.y = y; } }
    public struct Vector3 { public float x, y, z; public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; } }
    public struct Vector4 { public float x, y, z, w; public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; } }
    public struct Quaternion { public float x, y, z, w; public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; } }
    public struct Color { public float r, g, b, a; public Color(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; } }
    public static class Time { public static double timeAsDouble => 0; public static double unscaledTimeAsDouble => 0; }
    public class Object { }
    public class ScriptableObject : Object { }
    public class MonoBehaviour : Object { }
    public static class Debug { public static void LogException(System.Exception exception, Object context) { } }
    public sealed class SerializeField : System.Attribute { }
}

namespace UnityEngine.Assertions
{
    public static class Assert { [System.Diagnostics.Conditional(""UNITY_ASSERTIONS"")] public static void IsFalse(bool condition) { } [System.Diagnostics.Conditional(""UNITY_ASSERTIONS"")] public static void IsFalse(bool condition, string message) { } }
}";

        // source の Probe.Run() の戻り値
        public static object Run(string source)
        {
            var assembly = Compile(source);
            return assembly.GetType("Probe").GetMethod("Run").Invoke(null, null);
        }

        public static Assembly Compile(string source)
        {
            var output = Generate(source, out var generatorDiagnostics);
            Assert.That(generatorDiagnostics, Is.Empty);

            using var stream = new MemoryStream();
            var result = output.Emit(stream);
            // Runtime 自身の警告（ビルダーが設定するフィールドなど）は見ない
            var errors = result.Diagnostics
                .Where(d => d.Severity == DiagnosticSeverity.Error || d.Severity == DiagnosticSeverity.Warning && !IsRuntime(d.Location))
                .Select(d => d.ToString());
            Assert.That(errors, Is.Empty);
            return Assembly.Load(stream.ToArray());
        }

        // ジェネレータの診断の ID.
        // 生成後に C# のエラーが無いことも確かめる（エラーのある型にはコードを生成しないので、生成コードのエラーが重ならない）
        public static string[] GetDiagnosticIds(string source)
        {
            var output = Generate(source, out var generatorDiagnostics);
            var errors = output.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).Select(d => d.ToString());
            Assert.That(errors, Is.Empty);
            return generatorDiagnostics.Select(d => d.Id).ToArray();
        }

        static Compilation Generate(string source, out ImmutableArray<Diagnostic> generatorDiagnostics)
        {
            var options = new CSharpParseOptions(LanguageVersion.CSharp9);
            var trees = Directory.GetFiles(GetRuntimeDirectory(), "*.cs", SearchOption.AllDirectories)
                .Where(path => Path.GetFileName(path) != "AssemblyInfo.cs")
                .Select(path => CSharpSyntaxTree.ParseText(File.ReadAllText(path), options, path))
                .Append(CSharpSyntaxTree.ParseText(Stub, options))
                .Append(CSharpSyntaxTree.ParseText(source, options));

            var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")).Split(Path.PathSeparator)
                .Select(path => MetadataReference.CreateFromFile(path));

            var compilation = CSharpCompilation.Create("Nodes", trees, references,
                new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Disable));

            CSharpGeneratorDriver.Create(new KodamaGenerator()).WithUpdatedParseOptions(options)
                .RunGeneratorsAndUpdateCompilation(compilation, out var output, out generatorDiagnostics);
            return output;
        }

        static bool IsRuntime(Location location) =>
            location.SourceTree != null && Path.GetFullPath(location.SourceTree.FilePath).StartsWith(Path.GetFullPath(GetRuntimeDirectory()));

        static string GetRuntimeDirectory([CallerFilePath] string path = "") =>
            Path.Combine(Path.GetDirectoryName(path), "../../Packages/com.doguto.kodama/Runtime");
    }
}
