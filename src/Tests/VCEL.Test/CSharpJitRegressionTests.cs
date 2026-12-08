using System;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using NUnit.Framework;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Text;
using Microsoft.CSharp.RuntimeBinder;
using VCEL.Core.Expression.Impl;
using VCEL.CSharp;

namespace VCEL.Test;

public class CSharpJitRegressionTests
{
    [Test]
    public void GeneratedStringEqualityConditionRemainsStableAfterJitOptimization()
    {
        var type = CompileCalculation("OptimizedStringEqualityCondition", GenerateExpression());
        var calculate = (Func<object, object>)Delegate.CreateDelegate(
            typeof(Func<object, object>),
            null,
            type.GetMethod("Calculate")!);
        var row = new CalculationRow();

        for (var invocation = 0; invocation < 2_500_000; invocation++)
        {
            Assert.That(calculate(row), Is.EqualTo(-10),
                $"Generated calculation changed after invocation {invocation}.");
        }
    }

    private static string GenerateExpression() =>
        "(((bool?)(TypeOperation.EqualsChecked((object)((CSharpHelper.IsNumber((object)" +
        "((vcelContext.Category))) ? ((double)((vcelContext.Category))) : " +
        "((vcelContext.Category)))), (object)(\"PRIMARY\"))) ?? false) ? 10 : " +
        "(((bool?)(TypeOperation.EqualsChecked((object)((CSharpHelper.IsNumber((object)" +
        "((vcelContext.Direction))) ? ((double)((vcelContext.Direction))) : " +
        "((vcelContext.Direction)))), (object)(\"LEFT\"))) ?? false) ? -10 : 20))";

    private static Type CompileCalculation(string name, string expression)
    {
        var source = $$"""
                       using VCEL.Core.Expression.Impl;
                       using VCEL.CSharp;

                       namespace VCEL.Test.Generated
                       {
                           public sealed class {{name}}
                           {
                               public object Calculate(dynamic vcelContext)
                               {
                                   return {{expression}};
                               }
                           }
                       }
                       """;
        var frameworkPath = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        MetadataReference[] references =
        [
            MetadataReference.CreateFromFile(Path.Combine(frameworkPath, "netstandard.dll")),
            MetadataReference.CreateFromFile(Path.Combine(frameworkPath, "System.Runtime.dll")),
            MetadataReference.CreateFromFile(typeof(object).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(DynamicAttribute).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(CSharpArgumentInfo).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(TypeOperation).Assembly.Location),
            MetadataReference.CreateFromFile(typeof(CSharpHelper).Assembly.Location)
        ];
        var compilation = CSharpCompilation.Create(
            $"{name}.dll",
            [SyntaxFactory.ParseSyntaxTree(SourceText.From(source))],
            references,
            new CSharpCompilationOptions(
                OutputKind.DynamicallyLinkedLibrary,
                optimizationLevel: OptimizationLevel.Release));
        using var stream = new MemoryStream();
        var emitResult = compilation.Emit(stream);
        Assert.That(emitResult.Success, Is.True,
            () => string.Join(Environment.NewLine, emitResult.Diagnostics));

        return Assembly.Load(stream.ToArray()).GetType($"VCEL.Test.Generated.{name}", throwOnError: true)!;
    }

    public sealed class CalculationRow
    {
        public string Category => "SECONDARY";
        public string Direction => "LEFT";
    }
}
