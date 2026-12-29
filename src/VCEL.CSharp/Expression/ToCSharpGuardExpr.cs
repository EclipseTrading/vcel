using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using VCEL.Core.Expression.Impl;
using VCEL.Core.Helper;
using VCEL.Monad;

namespace VCEL.CSharp.Expression;

internal class ToCSharpGuardExpr : IExpression<string>
{
    internal const string StaticHelperPrefix = "__vcel_match_";
    private static int nextId;

    private readonly IReadOnlyList<(IExpression<string>, IExpression<string>)> guardClauses;
    private readonly IExpression<string>? otherwise;
    private readonly string? staticMethodName;
    private readonly CSharpMemberDependency? staticMemberDependency;

    public ToCSharpGuardExpr(
        IMonad<string> monad,
        IReadOnlyList<(IExpression<string>, IExpression<string>)> guardClauses,
        IExpression<string>? otherwise)
    {
        Monad = monad;
        this.guardClauses = guardClauses;
        this.otherwise = otherwise;

        if (guardClauses.Count > 1)
        {
            var hoisted = FindHoistableProperties(guardClauses);
            if (hoisted.Count > 0)
            {
                var id = Interlocked.Increment(ref nextId);
                staticMethodName = $"{StaticHelperPrefix}{id}";
                var context = new CSharpObjectContext(monad, Constants.DefaultContext);
                var overrides = new Dictionary<string, Func<string>>(hoisted.Count);
                var locals = new List<string>(hoisted.Count);

                for (var i = 0; i < hoisted.Count; i++)
                {
                    var propName = hoisted[i];
                    var localName = $"__vcel_p{i}";
                    locals.Add($"var {localName} = {context.Value}.{propName};");
                    overrides[propName] = () => localName;
                }

                var hoistedContext = context.WithOverrides(overrides);
                var body = EvaluateInline(hoistedContext);
                var declaration =
                    $"private static object {staticMethodName}(dynamic {context.Value}) {{ {string.Join(" ", locals)} return {body}; }}";
                staticMemberDependency = new CSharpMemberDependency(staticMethodName, declaration);
            }
        }
    }

    public IMonad<string> Monad { get; }

    public IEnumerable<IDependency> Dependencies
    {
        get
        {
            var deps = guardClauses
                .SelectMany(g => g.Item1.Dependencies.Union(g.Item2.Dependencies))
                .Union(otherwise?.Dependencies ?? []);

            if (staticMemberDependency != null)
            {
                deps = deps
                    .Where(d => !ToCSharpLetExpr.IsStaticHelper(d))
                    .Append(staticMemberDependency);
            }

            return deps.Distinct();
        }
    }

    public string Evaluate(IContext<string> context)
    {
        if (staticMethodName != null && context is CSharpObjectContext { HasOverrides: false } rootContext)
        {
            return $"{staticMethodName}({rootContext.Value})";
        }

        return EvaluateInline(context);
    }

    private string EvaluateInline(IContext<string> context)
    {
        var guardCases = guardClauses
            .Select(gc => $"({CSharpConditionCode.Evaluate(gc.Item1, context)}) ? ({gc.Item2.Evaluate(context)}) : ")
            .ToList();
        var otherCase = otherwise == null ? "default" : $"({otherwise.Evaluate(context)})";
        guardCases.Add(otherCase);

        return $"({string.Join(" ", guardCases.ToArray())})";
    }

    private static List<string> FindHoistableProperties(IReadOnlyList<(IExpression<string>, IExpression<string>)> clauses)
    {
        var alwaysEvaluated = new HashSet<string>(StringComparer.Ordinal);
        CollectAlwaysEvaluatedProperties(clauses[0].Item1, alwaysEvaluated);
        if (alwaysEvaluated.Count == 0)
        {
            return [];
        }

        var counts = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var (condition, _) in clauses)
        {
            CollectConditionPropertyCounts(condition, counts);
        }

        var result = new List<string>();
        foreach (var prop in alwaysEvaluated)
        {
            if (counts.TryGetValue(prop, out var count) && count > 1)
            {
                result.Add(prop);
            }
        }

        return result;
    }

    private static void CollectAlwaysEvaluatedProperties(IExpression<string> expr, HashSet<string> props)
    {
        switch (expr)
        {
            case ToCSharpPropertyOp prop:
                props.Add(prop.Name);
                break;
            case ParenExpr<string> paren:
                CollectAlwaysEvaluatedProperties(paren.Expr, props);
                break;
            case ToCSharpNotOp not:
                CollectAlwaysEvaluatedProperties(not.Operand, props);
                break;
            case ToCSharpAndOp and:
                CollectAlwaysEvaluatedProperties(and.Left, props);
                break;
            case ToCSharpOrOp or:
                CollectAlwaysEvaluatedProperties(or.Left, props);
                break;
            case BinaryExprBase<string> binary:
                CollectAlwaysEvaluatedProperties(binary.Left, props);
                CollectAlwaysEvaluatedProperties(binary.Right, props);
                break;
        }
    }

    private static void CollectConditionPropertyCounts(IExpression<string> expr, Dictionary<string, int> counts)
    {
        switch (expr)
        {
            case ToCSharpPropertyOp prop:
                counts[prop.Name] = counts.TryGetValue(prop.Name, out var c) ? c + 1 : 1;
                break;
            case ParenExpr<string> paren:
                CollectConditionPropertyCounts(paren.Expr, counts);
                break;
            case ToCSharpNotOp not:
                CollectConditionPropertyCounts(not.Operand, counts);
                break;
            case BinaryExprBase<string> binary:
                CollectConditionPropertyCounts(binary.Left, counts);
                CollectConditionPropertyCounts(binary.Right, counts);
                break;
        }
    }
}