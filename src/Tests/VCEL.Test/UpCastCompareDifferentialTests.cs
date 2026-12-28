using System;
using NUnit.Framework;
using VCEL.Core.Expression.Impl;
using VCEL.Core.Helper;
using VCEL.CSharp;
using VCEL.Monad.Maybe;

namespace VCEL.Test;

public class UpCastCompareDifferentialTests
{
    private sealed class CustomComparable(int value) : IComparable
    {
        public int Value { get; } = value;

        public int CompareTo(object? obj)
            => obj is CustomComparable other ? Value.CompareTo(other.Value) : throw new ArgumentException("Unexpected type");
    }

    private static readonly object?[] CoreValues =
    [
        null,
        double.NaN,
        double.NegativeInfinity,
        double.PositiveInfinity,
        double.MinValue,
        double.MaxValue,
        double.Epsilon,
        -0.0d,
        0.0d,
        1.5d,
        -1.5d,
        float.NaN,
        float.NegativeInfinity,
        float.PositiveInfinity,
        float.MinValue,
        float.MaxValue,
        float.Epsilon,
        -0.0f,
        0.0f,
        1.5f,
        -1.5f,
        decimal.MinValue,
        decimal.MaxValue,
        decimal.Zero,
        1.5m,
        -1.5m,
        12345678901234567890.123456789m,
        long.MinValue,
        long.MaxValue,
        (1L << 53) + 1,
        -((1L << 53) + 1),
        0L,
        1L,
        -1L,
        int.MinValue,
        int.MaxValue,
        0,
        1,
        -1,
        short.MinValue,
        short.MaxValue,
        (short)0,
        (short)1,
        (short)-1,
        byte.MinValue,
        byte.MaxValue,
        (byte)1,
        (sbyte)-1,
        (ushort)1,
        1u,
        1ul,
        "A",
        "B",
        true,
        false,
        new DateTime(2026, 1, 1),
        new DateTime(2026, 1, 2),
        new CustomComparable(1),
        new CustomComparable(2)
    ];

    private static bool LegacyTryCompare(object? l, object? r, out int comparison)
    {
        if (l is IComparable cl && r?.GetType() == l?.GetType())
        {
            comparison = cl.CompareTo(r);
            return true;
        }

        if (l == null || r == null)
        {
            comparison = 0;
            return false;
        }

        var lv = l;
        var rv = r;
        // Legacy UpCastExtensions.UpCast has a float fall-through quirk where non-numeric right returns true.
        if (UpCastExtensions.UpCast(ref lv, ref rv) && lv is IComparable lc)
        {
            if (lv is float && !IsCoreNumeric(rv))
            {
                comparison = 0;
                return false;
            }

            comparison = lc.CompareTo(rv);
            return true;
        }

        comparison = 0;
        return false;
    }

    private static bool IsCoreNumeric(object value)
        => value is double or int or long or decimal or float or short or byte;

    private static bool TryConvertNumericToDouble(object? value, out double result)
    {
        switch (value)
        {
            case double d: result = d; return true;
            case int i: result = i; return true;
            case long l: result = l; return true;
            case decimal m: result = (double)m; return true;
            case float f: result = f; return true;
            case short s: result = s; return true;
            case byte b: result = b; return true;
            case sbyte sb: result = sb; return true;
            case ushort us: result = us; return true;
            case uint ui: result = ui; return true;
            case ulong ul: result = ul; return true;
            default: result = 0; return false;
        }
    }

    private static bool IsExtendedNumeric(object? value)
        => value is sbyte or ushort or uint or ulong;

    private static bool ExpectedTryCompare(object? l, object? r, out int comparison)
    {
        if (l is not null && r is not null && l.GetType() != r.GetType()
            && (IsExtendedNumeric(l) || IsExtendedNumeric(r))
            && TryConvertNumericToDouble(l, out var ld)
            && TryConvertNumericToDouble(r, out var rd))
        {
            comparison = ld.CompareTo(rd);
            return true;
        }

        return LegacyTryCompare(l, r, out comparison);
    }

    private static (bool Ok, int Sign, Type? ExceptionType) Invoke(Func<(bool Ok, int Cmp)> fn)
    {
        try
        {
            var (ok, cmp) = fn();
            return (ok, ok ? Math.Sign(cmp) : 0, null);
        }
        catch (Exception ex)
        {
            return (false, 0, ex.GetType());
        }
    }

    [Test]
    public void TryCompareMatchesLegacyUpCastForAllPairs()
    {
        var compared = 0;
        var exceptionsMatched = 0;
        foreach (var l in CoreValues)
        {
            foreach (var r in CoreValues)
            {
                var expected = Invoke(() =>
                {
                    var ok = ExpectedTryCompare(l, r, out var cmp);
                    return (ok, cmp);
                });
                var actual = Invoke(() =>
                {
                    var ok = UpCastExtensions.TryCompare(l, r, out var cmp);
                    return (ok, cmp);
                });

                Assert.That(actual, Is.EqualTo(expected),
                    $"Mismatch for ({l?.GetType().Name ?? "null"}:{l}) vs ({r?.GetType().Name ?? "null"}:{r})");

                if (expected.ExceptionType != null)
                {
                    exceptionsMatched++;
                }

                compared++;
            }
        }

        TestContext.WriteLine($"Verified {compared} operand pairs against legacy UpCast ({exceptionsMatched} matching exceptions).");
    }

    [Test]
    public void TypedOverloadsMatchLegacyUpCastForAllValues()
    {
        int[] ints = [int.MinValue, -1, 0, 1, 58200, int.MaxValue];
        long[] longs = [long.MinValue, -((1L << 53) + 1), -1L, 0L, 1L, (1L << 53) + 1, long.MaxValue];
        float[] floats = [float.NaN, float.NegativeInfinity, -1.5f, -0.0f, 0.0f, 1.5f, float.PositiveInfinity];
        double[] doubles = [double.NaN, double.NegativeInfinity, -1.5d, -0.0d, 0.0d, 1.5d, double.PositiveInfinity];

        var compared = 0;
        foreach (var l in CoreValues)
        {
            foreach (var r in ints)
            {
                Assert.That(
                    Invoke(() => (UpCastExtensions.TryCompare(l, r, out var cmp), cmp)),
                    Is.EqualTo(Invoke(() => (ExpectedTryCompare(l, r, out var cmp), cmp))),
                    $"{l?.GetType().Name ?? "null"}:{l} vs int:{r}");
                compared++;
            }

            foreach (var r in longs)
            {
                Assert.That(
                    Invoke(() => (UpCastExtensions.TryCompare(l, r, out var cmp), cmp)),
                    Is.EqualTo(Invoke(() => (ExpectedTryCompare(l, r, out var cmp), cmp))),
                    $"{l?.GetType().Name ?? "null"}:{l} vs long:{r}");
                compared++;
            }

            foreach (var r in floats)
            {
                Assert.That(
                    Invoke(() => (UpCastExtensions.TryCompare(l, r, out var cmp), cmp)),
                    Is.EqualTo(Invoke(() => (ExpectedTryCompare(l, r, out var cmp), cmp))),
                    $"{l?.GetType().Name ?? "null"}:{l} vs float:{r}");
                compared++;
            }

            foreach (var r in doubles)
            {
                Assert.That(
                    Invoke(() => (UpCastExtensions.TryCompare(l, r, out var cmp), cmp)),
                    Is.EqualTo(Invoke(() => (ExpectedTryCompare(l, r, out var cmp), cmp))),
                    $"{l?.GetType().Name ?? "null"}:{l} vs double:{r}");
                compared++;
            }
        }

        TestContext.WriteLine($"Verified {compared} typed overload pairs against legacy UpCast.");
    }

    [Test]
    public void ComparisonExpressionsAllocateZeroBytesOnMaybeMonad()
    {
        var monad = MaybeMonad.Instance;
        var gt = new GreaterThan<Maybe<object>>(monad, null!, null!);
        var ge = new GreaterOrEqual<Maybe<object>>(monad, null!, null!);
        var lt = new LessThan<Maybe<object>>(monad, null!, null!);
        var le = new LessOrEqual<Maybe<object>>(monad, null!, null!);

        object d = 10.5d;
        object i = 5;
        object l = 20L;
        object m = 10.5m;
        object f = 5.0f;

        for (var n = 0; n < 500; n++)
        {
            _ = gt.Evaluate(d, i);
            _ = ge.Evaluate(d, m);
            _ = lt.Evaluate(i, l);
            _ = le.Evaluate(f, i);
            _ = UpCastExtensions.TryCompare(d, i, out _);
            _ = UpCastExtensions.TryCompare(d, 5, out _);
            _ = CSharpHelper.UpCastCompare(d, i, ">");
        }

        const int iterations = 10000;
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var n = 0; n < iterations; n++)
        {
            _ = gt.Evaluate(d, i);
            _ = ge.Evaluate(d, m);
            _ = lt.Evaluate(i, l);
            _ = le.Evaluate(f, i);
            _ = UpCastExtensions.TryCompare(d, i, out _);
            _ = UpCastExtensions.TryCompare(d, 5, out _);
            _ = CSharpHelper.UpCastCompare(d, i, ">");
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        TestContext.WriteLine($"Total bytes for {iterations}x7 comparisons: {allocated}");
        Assert.That(allocated, Is.Zero);
    }
}
