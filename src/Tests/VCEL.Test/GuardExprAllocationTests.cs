using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using VCEL.Core.Expression.Impl;
using VCEL.Core.Lang;
using VCEL.Monad;
using VCEL.Monad.Maybe;

namespace VCEL.Test;

public class GuardExprAllocationTests
{
    private sealed class ConstantExpr<TMonad>(IMonad<TMonad> monad, TMonad value) : IExpression<TMonad>
    {
        public IMonad<TMonad> Monad { get; } = monad;
        public IEnumerable<IDependency> Dependencies => [];
        public TMonad Evaluate(IContext<TMonad> context) => value;
    }

    private sealed class MatchIndexContext<TMonad>(IMonad<TMonad> monad, int matchIndex) : IContext<TMonad>
    {
        public int MatchIndex { get; } = matchIndex;
        public IMonad<TMonad> Monad { get; } = monad;
        public TMonad Value => Monad.Unit;
        public bool TryGetAccessor(string propName, out IValueAccessor<TMonad> valueAccessor)
        {
            valueAccessor = null!;
            return false;
        }
        public bool TryGetContext(object o, out IContext<TMonad> context)
        {
            context = null!;
            return false;
        }
        public IContext<TMonad> OverrideName(string name, TMonad br) => this;
    }

    private sealed class IndexEqualsExpr<TMonad>(IMonad<TMonad> monad, int target) : IExpression<TMonad>
    {
        private readonly TMonad trueValue = monad.Lift(true);
        private readonly TMonad falseValue = monad.Lift(false);

        public IMonad<TMonad> Monad { get; } = monad;
        public IEnumerable<IDependency> Dependencies => [];
        public TMonad Evaluate(IContext<TMonad> context)
            => ((MatchIndexContext<TMonad>)context).MatchIndex == target ? trueValue : falseValue;
    }

    [TestCase(1, 0, true)]
    [TestCase(8, 0, true)]
    [TestCase(8, 4, true)]
    [TestCase(8, 7, true)]
    [TestCase(8, -1, true)]
    [TestCase(32, -1, true)]
    [TestCase(8, -1, false)]
    public void MaybeGuardExprItselfDoesNotAllocate(int clauseCount, int matchIndex, bool includeOtherwise)
    {
        var monad = MaybeMonad.Instance;
        var clauses = Enumerable.Range(0, clauseCount)
            .Select(i => ((IExpression<Maybe<object>>)new IndexEqualsExpr<Maybe<object>>(monad, i),
                (IExpression<Maybe<object>>)new ConstantExpr<Maybe<object>>(monad, monad.Lift($"hit-{i}"))))
            .ToList();
        var otherwise = includeOtherwise
            ? new ConstantExpr<Maybe<object>>(monad, monad.Lift("fallback"))
            : null;

        var guard = new GuardExpr<Maybe<object>>(monad, clauses, otherwise);
        var context = new MatchIndexContext<Maybe<object>>(monad, matchIndex);
        var expected = matchIndex >= 0 ? $"hit-{matchIndex}" : (includeOtherwise ? "fallback" : null);

        for (var i = 0; i < 100; i++)
        {
            guard.Evaluate(context);
        }

        const int iterations = 1000;
        object? last = null;
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < iterations; i++)
        {
            var r = guard.Evaluate(context);
            last = r.HasValue ? r.Value : null;
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.That(last, Is.EqualTo(expected));
        TestContext.WriteLine($"Maybe GuardExpr {clauseCount} clauses, match {matchIndex}, otherwise {includeOtherwise}: {allocated} bytes total");
        Assert.That(allocated, Is.Zero);
    }

    [TestCase(1, 0, true)]
    [TestCase(8, 7, true)]
    [TestCase(8, -1, true)]
    [TestCase(8, -1, false)]
    public void ExprGuardExprItselfDoesNotAllocate(int clauseCount, int matchIndex, bool includeOtherwise)
    {
        var monad = ExprMonad.Instance;
        var clauses = Enumerable.Range(0, clauseCount)
            .Select(i => ((IExpression<object?>)new IndexEqualsExpr<object?>(monad, i),
                (IExpression<object?>)new ConstantExpr<object?>(monad, monad.Lift($"hit-{i}"))))
            .ToList();
        var otherwise = includeOtherwise
            ? new ConstantExpr<object?>(monad, monad.Lift("fallback"))
            : null;

        var guard = new GuardExpr<object?>(monad, clauses, otherwise);
        var context = new MatchIndexContext<object?>(monad, matchIndex);
        var expected = matchIndex >= 0 ? $"hit-{matchIndex}" : (includeOtherwise ? "fallback" : null);

        for (var i = 0; i < 100; i++)
        {
            guard.Evaluate(context);
        }

        const int iterations = 1000;
        object? last = null;
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < iterations; i++)
        {
            last = guard.Evaluate(context);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.That(last, Is.EqualTo(expected));
        TestContext.WriteLine($"Expr GuardExpr {clauseCount} clauses, match {matchIndex}, otherwise {includeOtherwise}: {allocated} bytes total");
        Assert.That(allocated, Is.Zero);
    }

    [TestCase(1, 0, true, "hit-0")]
    [TestCase(8, 4, true, "hit-4")]
    [TestCase(8, -1, true, "fallback")]
    [TestCase(8, -1, false, null)]
    public void ParsedMaybeGuardReturnsExpectedResult(int clauseCount, int matchIndex, bool includeOtherwise, string? expected)
    {
        var clauses = Enumerable.Range(0, clauseCount)
            .Select(i => $"| Flag == {i} = 'hit-{i}'");
        var otherwise = includeOtherwise ? " | otherwise 'fallback'" : string.Empty;
        var parsed = VCExpression.ParseMaybe($"match {string.Join(" ", clauses)}{otherwise}");
        Assert.That(parsed.Success, Is.True);

        var result = parsed.Expression.Evaluate(new Dictionary<string, object> { ["Flag"] = matchIndex });
        Assert.That(result.HasValue ? result.Value : null, Is.EqualTo(expected));
    }
}
