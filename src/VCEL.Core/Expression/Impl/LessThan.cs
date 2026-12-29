using System;
using VCEL.Core.Helper;
using VCEL.Monad;

namespace VCEL.Core.Expression.Impl;

public class LessThan<T> : BinaryExprBase<T>
{
    public LessThan(
        IMonad<T> monad,
        IExpression<T> left,
        IExpression<T> right)
        : base(monad, left, right)
    {
    }
    public override T Evaluate(object? lv, object? rv)
        => UpCastExtensions.TryCompare(lv, rv, out var comparison)
            ? Monad.Lift(comparison < 0)
            : Monad.Unit;
}