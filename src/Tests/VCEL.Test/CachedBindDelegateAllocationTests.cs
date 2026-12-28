using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using VCEL.Core.Expression.Impl;
using VCEL.Monad;
using VCEL.Monad.Maybe;

namespace VCEL.Test;

public class CachedBindDelegateAllocationTests
{
    private sealed class ConstantExpr<TMonad>(IMonad<TMonad> monad, TMonad value) : IExpression<TMonad>
    {
        public IMonad<TMonad> Monad { get; } = monad;
        public IEnumerable<IDependency> Dependencies => [];
        public TMonad Evaluate(IContext<TMonad> context) => value;
    }

    private sealed class StubContext<TMonad>(IMonad<TMonad> monad) : IContext<TMonad>
    {
        public IMonad<TMonad> Monad { get; } = monad;
        public TMonad Value => Monad.Unit;
        public bool TryGetAccessor(string propName, out IValueAccessor<TMonad> valueAccessor)
        {
            valueAccessor = null!;
            return false;
        }
        public bool TryGetContext(object o, out IContext<TMonad> context)
        {
            context = this;
            return true;
        }
        public IContext<TMonad> OverrideName(string name, TMonad br) => this;
    }

    private sealed class CountingMonad<TMonad>(IMonad<TMonad> inner) : IMonad<TMonad>
    {
        public int BindCalls { get; private set; }
        public TMonad Unit => inner.Unit;
        public TMonad Lift<TValue>(TValue value) => inner.Lift(value);
        public TMonad Bind(TMonad m, Func<object?, TMonad> f)
        {
            BindCalls++;
            return inner.Bind(m, f);
        }
        public TMonad Bind(TMonad m, IContext<TMonad> context, Func<object?, IContext<TMonad>, TMonad> f)
        {
            BindCalls++;
            return inner.Bind(m, context, f);
        }
        public TMonad Bind<TValue>(TMonad m, IContext<TMonad> context, Func<object?, IContext<TMonad>, TValue, TMonad> f, TValue value)
        {
            BindCalls++;
            return inner.Bind(m, context, f, value);
        }
        public TMonad Bind(TMonad m, TMonad b, Func<object?, object?, TMonad> f)
        {
            BindCalls++;
            return inner.Bind(m, b, f);
        }
    }

    [Test]
    public void ObjectMemberDoesNotAllocate()
    {
        var monad = ExprMonad.Instance;
        var context = new StubContext<object?>(monad);
        var expr = new ObjectMember<object?>(
            monad,
            new ConstantExpr<object?>(monad, "target"),
            new ConstantExpr<object?>(monad, "member-value"));

        var allocated = Measure(expr, context, out var result);
        Assert.That(result, Is.EqualTo("member-value"));
        TestContext.WriteLine($"ObjectMember: {allocated} bytes total");
        Assert.That(allocated, Is.Zero);
    }

    [Test]
    public void InSetExprDoesNotAllocateDelegate()
    {
        var monad = MaybeMonad.Instance;
        var context = new StubContext<Maybe<object>>(monad);
        var set = new HashSet<object> { "alpha", "beta" };
        var expr = new InSetExpr<Maybe<object>>(
            monad,
            new ConstantExpr<Maybe<object>>(monad, monad.Lift("alpha")),
            set);

        var allocated = Measure(expr, context, out var result);
        Assert.That(result.HasValue && Equals(result.Value, true), Is.True);
        TestContext.WriteLine($"InSetExpr: {allocated} bytes total (boxed bool only = 24000)");
        Assert.That(allocated, Is.LessThanOrEqualTo(24_000));
    }

    [Test]
    public void SpreadExprDoesNotAllocate()
    {
        var monad = MaybeMonad.Instance;
        var context = new StubContext<Maybe<object>>(monad);
        ICollection items = new[] { "a", "b" };
        var expr = new SpreadExpr<Maybe<object>>(
            monad,
            new ConstantExpr<Maybe<object>>(monad, monad.Lift(items)));

        var allocated = Measure(expr, context, out var result);
        Assert.That(result.HasValue && ReferenceEquals(result.Value, items), Is.True);
        TestContext.WriteLine($"SpreadExpr: {allocated} bytes total");
        Assert.That(allocated, Is.Zero);
    }

    [Test]
    public void NotExprDoesNotAllocateDelegate()
    {
        var monad = MaybeMonad.Instance;
        var context = new StubContext<Maybe<object>>(monad);
        var expr = new NotExpr<Maybe<object>>(
            monad,
            new ConstantExpr<Maybe<object>>(monad, monad.Lift(true)));

        var allocated = Measure(expr, context, out var result);
        Assert.That(result.HasValue && Equals(result.Value, false), Is.True);
        TestContext.WriteLine($"NotExpr: {allocated} bytes total (boxed bool only = 24000)");
        Assert.That(allocated, Is.LessThanOrEqualTo(24_000));
    }

    [Test]
    public void UnaryMinusExprDoesNotAllocateDelegate()
    {
        var monad = MaybeMonad.Instance;
        var context = new StubContext<Maybe<object>>(monad);
        var expr = new UnaryMinusExpr<Maybe<object>>(
            monad,
            new ConstantExpr<Maybe<object>>(monad, monad.Lift(42)));

        var allocated = Measure(expr, context, out var result);
        Assert.That(result.HasValue && Equals(result.Value, -42), Is.True);
        TestContext.WriteLine($"UnaryMinusExpr: {allocated} bytes total (boxed int only = 24000)");
        Assert.That(allocated, Is.LessThanOrEqualTo(24_000));
    }

    [Test]
    public void MaybeDivideDoesNotAllocateDelegate()
    {
        var monad = MaybeMonad.Instance;
        var context = new StubContext<Maybe<object>>(monad);
        var expr = new MaybeDivide(
            monad,
            new ConstantExpr<Maybe<object>>(monad, monad.Lift(10d)),
            new ConstantExpr<Maybe<object>>(monad, monad.Lift(2d)));

        var allocated = Measure(expr, context, out var result);
        Assert.That(result.HasValue && Equals(result.Value, 5d), Is.True);
        TestContext.WriteLine($"MaybeDivide: {allocated} bytes total (boxed double only = 24000)");
        Assert.That(allocated, Is.LessThanOrEqualTo(24_000));
    }

    [Test]
    public void ObjectMemberUsesContextBindOverload()
    {
        var monad = new CountingMonad<object?>(ExprMonad.Instance);
        var context = new StubContext<object?>(monad);
        var expr = new ObjectMember<object?>(
            monad,
            new ConstantExpr<object?>(monad, "target"),
            new ConstantExpr<object?>(monad, "member-value"));

        var result = expr.Evaluate(context);
        Assert.That(result, Is.EqualTo("member-value"));
        Assert.That(monad.BindCalls, Is.EqualTo(1));
    }

    private static long Measure<TMonad>(IExpression<TMonad> expr, IContext<TMonad> context, out TMonad last)
    {
        for (var i = 0; i < 100; i++)
        {
            expr.Evaluate(context);
        }

        const int iterations = 1000;
        last = default!;
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < iterations; i++)
        {
            last = expr.Evaluate(context);
        }

        return GC.GetAllocatedBytesForCurrentThread() - before;
    }
}
