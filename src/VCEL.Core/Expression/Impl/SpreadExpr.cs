using System;
using System.Collections;
using System.Collections.Generic;
using VCEL.Monad;

namespace VCEL.Core.Expression.Impl;

public class SpreadExpr<TMonad> : IExpression<TMonad>
{
    private readonly Func<object?, TMonad> bindFunc;

    public SpreadExpr(IMonad<TMonad> monad, IExpression<TMonad> list)
    {
        Monad = monad;
        List = list;
        bindFunc = Bind;
    }

    public IMonad<TMonad> Monad { get;}
    public IExpression<TMonad> List { get; }

    public IEnumerable<IDependency> Dependencies => List.Dependencies;

    public TMonad Evaluate(IContext<TMonad> context)
    {
        var value = List.Evaluate(context);
        return Monad.Bind(value, bindFunc);
    }

    private TMonad Bind(object? v) => v is ICollection c ? Monad.Lift(c) : Monad.Unit;
}