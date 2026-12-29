using System;
using System.Linq;
using NUnit.Framework;
using VCEL.CSharp;
using VCEL.CSharp.CodeGen;

namespace VCEL.Test;

public class CSharpMatchAllocationTests
{
    public sealed class Row
    {
        public string? Code { get; set; } = "";
    }

    [TestCase(1, -1, false, true)]
    [TestCase(128, -1, false, true)]
    [TestCase(128, 0, false, true)]
    [TestCase(128, 127, false, true)]
    [TestCase(128, -1, true, true)]
    [TestCase(128, 127, true, true)]
    [TestCase(128, -1, false, false)]
    [TestCase(128, 127, false, false)]
    [TestCase(128, -2, false, false)]
    public void MatchDoesNotBoxEachEqualityCondition(
        int clauseCount, int matchingIndex, bool useNotEqual, bool includeOtherwise)
    {
        var text = "match " + string.Join(" ", Enumerable.Range(0, clauseCount)
            .Select(i => useNotEqual
                ? $"| !(Code != '{i}') = {i + 1}"
                : $"| Code == '{i}' = {i + 1}")) + (includeOtherwise ? " | otherwise 0" : "");
        var (code, members) = CSharpCodeSnapshotTests.Generate(text);
        var (type, errors) = CodeGenCSharpClass.Generate("MatchAllocation", code, members);
        Assert.That(errors, Is.Null, () => string.Join(Environment.NewLine, errors!.Diagnostics));
        Assert.That(type, Is.Not.Null);
        var evaluate = type!.GetMethod("Evaluate")!.CreateDelegate<Func<object, object?>>();
        var row = new Row { Code = matchingIndex == -2 ? null : matchingIndex.ToString() };

        for (var i = 0; i < 100; i++)
        {
            evaluate(row);
        }

        const int iterations = 1000;
        object? result = null;
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < iterations; i++)
        {
            result = evaluate(row);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.That(result, Is.EqualTo(Math.Max(0, matchingIndex + 1)));
        TestContext.WriteLine($"{clauseCount} clauses, match {matchingIndex}: {allocated / iterations} bytes/evaluation");
        Assert.That(allocated, Is.LessThanOrEqualTo(32L * iterations),
            "Only the numeric result may be boxed, not each Boolean condition.");
    }

    public sealed class NumericRow
    {
        public int Reads { get; private set; }
        public double Value { get; set; }
        public double Baseline { get; set; }
        public double Tracked { get { Reads++; return Value; } }
    }

    [Test]
    public void LetUsesStaticHelperWithoutDelegateAllocation()
    {
        var parser = new VCEL.Core.Lang.ExpressionParser<string>(
            new ToCSharpCodeFactory(VCEL.Expression.ConcatStringMonad.Instance));
        var parsed = parser.Parse("let x = Code in x");
        Assert.That(parsed.Success, Is.True);

        var members = parsed.Expression.Dependencies
            .OfType<CSharpMemberDependency>()
            .Select(d => d.Declaration)
            .ToArray();
        var code = parsed.Expression.Evaluate(
            new CSharpObjectContext(VCEL.Expression.ConcatStringMonad.Instance, VCEL.Core.Helper.Constants.DefaultContext));

        Assert.That(code, Does.StartWith("__vcel_let_"));
        Assert.That(code, Does.Not.Contain("new Func<"));
        Assert.That(members, Has.Length.EqualTo(1));
        Assert.That(members[0], Does.StartWith("private static object __vcel_let_"));

        var (type, errors) = CodeGenCSharpClass.Generate("LetStaticHelperTest", code, members);
        Assert.That(errors, Is.Null, () => string.Join(Environment.NewLine, errors!.Diagnostics));
        var evaluate = type!.GetMethod("Evaluate")!.CreateDelegate<Func<object, object?>>();
        var row = new Row { Code = "HSI" };

        for (var i = 0; i < 100; i++)
        {
            _ = evaluate(row);
        }

        const int iterations = 1000;
        object? result = null;
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < iterations; i++)
        {
            result = evaluate(row);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.That(result, Is.EqualTo("HSI"));
        TestContext.WriteLine($"let x = Code in x: {allocated / (double)iterations} bytes/evaluation");
        Assert.That(allocated, Is.Zero,
            "No Func<dynamic, object> delegate should be allocated per evaluation.");
    }

    [Test]
    public void NestedLetStillEvaluatesCorrectly()
    {
        var parsed = CSharpExpression.ParseDelegate(
            "let x = Value + 1 in let y = x + 2 in y * 3");
        Assert.That(parsed.Success, Is.True);
        var row = new NumericRow { Value = 2d };
        Assert.That(parsed.Expression.Evaluate(row), Is.EqualTo(15d));
    }

    [Test]
    public void MatchHoistsRepeatedConditionPropertyIntoSingleRead()
    {
        var clauses = Enumerable.Range(0, 67)
            .Select(i => $"| Tracked > {58200 - i * 300} = {67 - i}");
        var text = "match " + string.Join(" ", clauses) + " | otherwise 1";
        var parsed = CSharpExpression.ParseDelegate(text);
        Assert.That(parsed.Success, Is.True);
        var row = new NumericRow { Value = 30000d };

        var result = parsed.Expression.Evaluate(row);
        Assert.That(result, Is.EqualTo(1));
        Assert.That(row.Reads, Is.EqualTo(1),
            "Tracked should be read once into a hoisted local instead of 67 times.");
    }

    public sealed class ObjectNumericRow
    {
        public object? Value { get; set; }
    }

    [TestCase(67, 30000d, 1)]
    [TestCase(67, 50000d, 39)]
    [TestCase(67, 59000d, 67)]
    public void NumericThresholdMatchDoesNotBoxOperandsOrLiterals(
        int clauseCount, double value, int expected)
    {
        var clauses = Enumerable.Range(0, clauseCount)
            .Select(i => $"| Value > {58200 - i * 300} = {clauseCount - i}");
        var text = "match " + string.Join(" ", clauses) + " | otherwise 1";
        var (code, members) = CSharpCodeSnapshotTests.Generate(text);
        var (type, errors) = CodeGenCSharpClass.Generate("NumericMatchAllocation", code, members);
        Assert.That(errors, Is.Null, () => string.Join(Environment.NewLine, errors!.Diagnostics));
        var evaluate = type!.GetMethod("Evaluate")!.CreateDelegate<Func<object, object?>>();
        var row = new ObjectNumericRow { Value = value };

        for (var i = 0; i < 100; i++)
        {
            evaluate(row);
        }

        const int iterations = 1000;
        object? result = null;
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < iterations; i++)
        {
            result = evaluate(row);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.That(result, Is.EqualTo(expected));
        TestContext.WriteLine($"{clauseCount} clauses, value {value}: {allocated / iterations} bytes/evaluation");
        Assert.That(allocated, Is.LessThanOrEqualTo(32L * iterations),
            "Only the numeric result may be boxed, not the comparison operands or literals.");
    }

    [Test]
    public void UpCastCompareHandlesNumericPairsAndNaNWithoutAllocating()
    {
        object d = 50000d;
        object i = 58200;
        object l = 58200L;
        object m = 58200m;
        object f = 58200f;
        object nan = double.NaN;

        // Warm up
        _ = CSharpHelper.UpCastCompare(d, i, ">");
        _ = CSharpHelper.UpCastCompare(i, d, ">");
        _ = CSharpHelper.UpCastCompare(d, l, ">");
        _ = CSharpHelper.UpCastCompare(d, m, ">");
        _ = CSharpHelper.UpCastCompare(m, i, ">");
        _ = CSharpHelper.UpCastCompare(f, i, ">");
        _ = CSharpHelper.UpCastCompare(d, 58200, ">");

        const int iterations = 10000;
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var n = 0; n < iterations; n++)
        {
            _ = CSharpHelper.UpCastCompare(d, i, ">");
            _ = CSharpHelper.UpCastCompare(i, d, ">");
            _ = CSharpHelper.UpCastCompare(d, l, ">");
            _ = CSharpHelper.UpCastCompare(d, m, ">");
            _ = CSharpHelper.UpCastCompare(m, i, ">");
            _ = CSharpHelper.UpCastCompare(f, i, ">");
            _ = CSharpHelper.UpCastCompare(d, 58200, ">");
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.That(allocated, Is.Zero);

        // Preserve IComparable.CompareTo semantics for NaN.
        Assert.That(CSharpHelper.UpCastCompare(nan, i, "<"), Is.True);
        Assert.That(CSharpHelper.UpCastCompare(nan, i, ">"), Is.False);
        Assert.That(CSharpHelper.UpCastCompare(d, double.NaN, ">"), Is.True);
        Assert.That(CSharpHelper.UpCastCompare(nan, 58200, "<"), Is.True);
    }

    [Test]
    public void MaybeMonadCachesBooleanBoxes()
    {
        var monad = VCEL.Monad.Maybe.MaybeMonad.Instance;
        var t1 = monad.Lift(true);
        var t2 = monad.Lift(true);
        var f1 = monad.Lift(false);
        var f2 = monad.Lift(false);
        var nt = monad.Lift((bool?)true);
        var nf = monad.Lift((bool?)false);
        var nn1 = monad.Lift((bool?)null);
        var nn2 = monad.Lift((bool?)null);

        Assert.That(t1.HasValue, Is.True);
        Assert.That(t1.Value, Is.SameAs(t2.Value));
        Assert.That(t1.Value, Is.SameAs(nt.Value));
        Assert.That(f1.Value, Is.SameAs(f2.Value));
        Assert.That(f1.Value, Is.SameAs(nf.Value));
        Assert.That(nn1.HasValue, Is.True);
        Assert.That(nn1.Value, Is.Null);
        Assert.That(nn2.HasValue, Is.True);
        Assert.That(nn2.Value, Is.Null);

        const int iterations = 10000;
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < iterations; i++)
        {
            _ = monad.Lift(i % 2 == 0);
            _ = monad.Lift(i % 3 == 0 ? (bool?)true : i % 3 == 1 ? false : null);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.That(allocated, Is.Zero);
    }
}
