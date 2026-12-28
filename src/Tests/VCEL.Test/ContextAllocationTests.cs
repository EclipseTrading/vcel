using System;
using System.Collections.Generic;
using NUnit.Framework;
using VCEL.Core;
using VCEL.Core.Lang;
using VCEL.CSharp;
using VCEL.Expression;
using VCEL.JS;
using VCEL.Monad;
using VCEL.Monad.Maybe;

namespace VCEL.Test;

public class ContextAllocationTests
{
    public sealed class SampleRow
    {
        public string Name { get; set; } = "abc";
    }

    [Test]
    public void ContextsAndAccessorsAreReferenceTypesAndNeverBox()
    {
        var dict = new Dictionary<string, object> { ["Name"] = "abc" };
        var dictContext = new DictionaryContext<Maybe<object>>(MaybeMonad.Instance, dict);
        var objContext = new ObjectContext<Maybe<object>>(MaybeMonad.Instance, new SampleRow());
        var csharpContext = new CSharpObjectContext(ConcatStringMonad.Instance, new object());
        var jsContext = new JsObjectContext(ConcatStringMonad.Instance, new object());
        var overrideContext = dictContext.OverrideName("Name", Maybe<object>.Some("override"));

        Assert.Multiple(() =>
        {
            Assert.That(typeof(DictionaryContext<Maybe<object>>).IsValueType, Is.False);
            Assert.That(typeof(DictionaryAccessor<Maybe<object>>).IsValueType, Is.False);
            Assert.That(typeof(ObjectContext<Maybe<object>>).IsValueType, Is.False);
            Assert.That(typeof(PropertyValueAccessor<Maybe<object>>).IsValueType, Is.False);
            Assert.That(typeof(OverrideContext<Maybe<object>>).IsValueType, Is.False);
            Assert.That(typeof(CSharpObjectContext).IsValueType, Is.False);
            Assert.That(typeof(CSharpPropertyValueAccessor).IsValueType, Is.False);
            Assert.That(typeof(JsPropertyValueAccessor).IsValueType, Is.False);
            Assert.That(overrideContext.GetType().IsValueType, Is.False);
        });

        Assert.That(dictContext.TryGetAccessor("Name", out var dictAccessor), Is.True);
        Assert.That(objContext.TryGetAccessor("Name", out var objAccessor), Is.True);
        Assert.That(csharpContext.TryGetAccessor("Name", out var csharpAccessor), Is.True);
        Assert.That(jsContext.TryGetAccessor("Name", out var jsAccessor), Is.True);
        Assert.That(overrideContext.TryGetAccessor("Name", out var overrideAccessor), Is.True);

        Assert.Multiple(() =>
        {
            Assert.That(dictAccessor!.GetType().IsValueType, Is.False);
            Assert.That(objAccessor!.GetType().IsValueType, Is.False);
            Assert.That(csharpAccessor!.GetType().IsValueType, Is.False);
            Assert.That(jsAccessor!.GetType().IsValueType, Is.False);
            Assert.That(overrideAccessor!.GetType().IsValueType, Is.False);
        });
    }

    [Test]
    public void ReusedDictionaryContextEvaluatesPropertyWithZeroAllocations()
    {
        var parser = new ExpressionParser<Maybe<object>>(new MaybeExpressionFactory(MaybeMonad.Instance));
        var parsed = parser.Parse("Name");
        Assert.That(parsed.Success, Is.True);

        var dict = new Dictionary<string, object> { ["Name"] = "abc" };
        var context = new DictionaryContext<Maybe<object>>(MaybeMonad.Instance, dict);

        for (var i = 0; i < 100; i++)
        {
            _ = parsed.Expression.Evaluate(context);
        }

        const int iterations = 1000;
        Maybe<object> result = default;
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < iterations; i++)
        {
            result = parsed.Expression.Evaluate(context);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.That(result.Value, Is.EqualTo("abc"));
        Assert.That(allocated, Is.EqualTo(0L));
    }

    [Test]
    public void ReusedObjectContextEvaluatesPropertyWithZeroAllocations()
    {
        var parser = new ExpressionParser<Maybe<object>>(new MaybeExpressionFactory(MaybeMonad.Instance));
        var parsed = parser.Parse("Name");
        Assert.That(parsed.Success, Is.True);

        var context = new ObjectContext<Maybe<object>>(MaybeMonad.Instance, new SampleRow());

        for (var i = 0; i < 100; i++)
        {
            _ = parsed.Expression.Evaluate(context);
        }

        const int iterations = 1000;
        Maybe<object> result = default;
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < iterations; i++)
        {
            result = parsed.Expression.Evaluate(context);
        }

        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.That(result.Value, Is.EqualTo("abc"));
        Assert.That(allocated, Is.EqualTo(0L));
    }
}
