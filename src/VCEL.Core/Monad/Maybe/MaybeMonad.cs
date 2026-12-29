using System;

namespace VCEL.Monad.Maybe;

public class MaybeMonad : IMonad<Maybe<object>>
{
    private static readonly Maybe<object> BoxedTrue = Maybe<object>.Some(true);
    private static readonly Maybe<object> BoxedFalse = Maybe<object>.Some(false);
    private static readonly Maybe<object> BoxedNull = Maybe<object>.Some(null!);

    public Maybe<object> Unit => Maybe<object>.None;

    public Maybe<object> Lift<TValue>(TValue value)
    {
        if (typeof(TValue) == typeof(bool))
        {
            return (bool)(object)value! ? BoxedTrue : BoxedFalse;
        }

        if (typeof(TValue) == typeof(bool?))
        {
            var nullable = (bool?)(object)value!;
            return nullable.HasValue ? (nullable.Value ? BoxedTrue : BoxedFalse) : BoxedNull;
        }

        return Maybe<object>.Some(value!);
    }

    public Maybe<object> Bind(Maybe<object> m, Func<object, Maybe<object>> f)
    {
        if (!m.HasValue)
        {
            return Maybe<object>.None;
        }

        return f(m.Value);
    }

    public Maybe<object> Bind(Maybe<object> m, IContext<Maybe<object>> context, Func<object?, IContext<Maybe<object>>, Maybe<object>> f)
    {
        if (!m.HasValue)
        {
            return Maybe<object>.None;
        }

        return f(m.Value, context);
    }

    public Maybe<object> Bind<TValue>(Maybe<object> m, IContext<Maybe<object>> context, Func<object?, IContext<Maybe<object>>, TValue, Maybe<object>> f, TValue value)
    {
        if (!m.HasValue)
        {
            return Maybe<object>.None;
        }

        return f(m.Value, context, value);
    }

    public Maybe<object> Bind(Maybe<object> m, Maybe<object> b, Func<object, object, Maybe<object>> f)
    {
        if (!m.HasValue || !b.HasValue)
        {
            return Maybe<object>.None;
        }

        return f(m.Value, b.Value);
    }

    public static MaybeMonad Instance { get; } = new MaybeMonad();
}