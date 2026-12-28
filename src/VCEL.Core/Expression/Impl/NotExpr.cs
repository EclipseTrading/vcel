using System;
using System.Collections.Generic;
using VCEL.Monad;

namespace VCEL.Core.Expression.Impl;

public class NotExpr<TMonad> : IExpression<TMonad>
{
    private readonly Func<object?, TMonad> bindFunc;

    public IExpression<TMonad> Expr { get; }

    public NotExpr(
        IMonad<TMonad> monad,
        IExpression<TMonad> expr)
    {
        Monad = monad;
        this.Expr = expr;
        bindFunc = Bind;
    }

    public IMonad<TMonad> Monad { get; }

    public IEnumerable<IDependency> Dependencies => Expr.Dependencies;

    public TMonad Evaluate(IContext<TMonad> context)
    {
        var result = Expr.Evaluate(context);
        return Monad.Bind(result, bindFunc);
    }

    private TMonad Bind(object? o) => Monad.Lift(o is bool b ? !b : (bool?)null);

    public override string ToString() => $"!{Expr}";
}