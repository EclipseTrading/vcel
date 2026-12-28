using System;
using System.Collections.Generic;
using VCEL.Monad;

namespace VCEL.Core.Expression.Impl;

public class InSetExpr<T> : IExpression<T>
{
    private readonly Func<object?, T> containsFunc;

    public InSetExpr(
        IMonad<T> monad,
        IExpression<T> left,
        ISet<object> set)
    {
        Monad = monad;
        Left = left;
        Set = set;
        containsFunc = Contains;
    }

    public IExpression<T> Left { get; }
    public ISet<object> Set { get; }
    public IMonad<T> Monad { get; }
    public IEnumerable<IDependency> Dependencies => Left.Dependencies;

    public virtual T Evaluate(IContext<T> context)
    {
        var l = Left.Evaluate(context);
        return Monad.Bind(l, containsFunc);
    }

    private T Contains(object? lv) => Monad.Lift(Set.Contains(lv!));
}