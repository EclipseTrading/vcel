using System;
using System.Collections.Generic;
using System.Linq;
using VCEL.Monad;

namespace VCEL.Core.Expression.Impl;

public class GuardExpr<TMonad> : IExpression<TMonad>
{
    private readonly Func<object?, IContext<TMonad>, int, TMonad> bindNextFunc;

    public IReadOnlyList<(IExpression<TMonad> Cond, IExpression<TMonad> Res)> Clauses { get; }
    public IExpression<TMonad>? Otherwise { get; }

    public GuardExpr(
        IMonad<TMonad> monad,
        IReadOnlyList<(IExpression<TMonad>, IExpression<TMonad>)> clauses,
        IExpression<TMonad>? otherwise)
    {
        Monad = monad;
        Clauses = clauses;
        Otherwise = otherwise;
        bindNextFunc = BindNext;
    }

    public IMonad<TMonad> Monad { get; }

    public IEnumerable<IDependency> Dependencies
        => Clauses
            .SelectMany(c => c.Cond.Dependencies.Union(c.Res.Dependencies))
            .Union(Otherwise?.Dependencies ?? Array.Empty<IDependency>())
            .Distinct();


    public TMonad Evaluate(IContext<TMonad> context)
        => EvalClause(context, 0);

    private TMonad EvalClause(IContext<TMonad> context, int index)
    {
        if (index >= Clauses.Count)
        {
            return Otherwise == null ? Monad.Unit : Otherwise.Evaluate(context);
        }

        var result = Clauses[index].Cond.Evaluate(context);
        return Monad.Bind(result, context, bindNextFunc, index);
    }

    private TMonad BindNext(object? r, IContext<TMonad> context, int index)
        => r is bool b
            ? (b ? Clauses[index].Res.Evaluate(context) : EvalClause(context, index + 1))
            : Monad.Unit;
}