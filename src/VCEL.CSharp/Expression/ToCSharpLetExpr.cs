using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using VCEL.Core.Helper;
using VCEL.Monad;

namespace VCEL.CSharp.Expression;

internal sealed class ToCSharpLetExpr : IExpression<string>
{
    internal const string StaticHelperPrefix = "__vcel_let_";
    private static int nextId;

    private readonly IReadOnlyList<(string, IExpression<string>)> bindings;
    private readonly IExpression<string> expr;
    private readonly HashSet<string> bindingNames;
    private readonly string staticMethodName;
    private readonly CSharpMemberDependency staticMemberDependency;

    public ToCSharpLetExpr(
        IMonad<string> monad,
        IReadOnlyList<(string, IExpression<string>)> bindings,
        IExpression<string> expr)
    {
        Monad = monad;
        this.bindings = bindings;
        this.expr = expr;
        bindingNames = new HashSet<string>(bindings.Select(b => b.Item1));

        var id = Interlocked.Increment(ref nextId);
        staticMethodName = $"{StaticHelperPrefix}{id}";
        var context = new CSharpObjectContext(monad, Constants.DefaultContext);
        BuildBody(context, out var letClauses, out var returnClause);
        var declaration =
            $"private static object {staticMethodName}(dynamic {context.Value}) {{ {letClauses}; return ({returnClause}); }}";
        staticMemberDependency = new CSharpMemberDependency(staticMethodName, declaration);
    }

    public IMonad<string> Monad { get; }

    internal static bool IsStaticHelper(IDependency dependency)
        => dependency is CSharpMemberDependency m &&
           (m.Name.StartsWith(StaticHelperPrefix, StringComparison.Ordinal) ||
            m.Name.StartsWith(ToCSharpGuardExpr.StaticHelperPrefix, StringComparison.Ordinal));

    public IEnumerable<IDependency> Dependencies
        => bindings
            .SelectMany(b => b.Item2.Dependencies)
            .Union(expr.Dependencies.Where(d => !(d is PropDependency p && bindingNames.Contains(p.Name))))
            .Where(d => !IsStaticHelper(d))
            .Append(staticMemberDependency)
            .Distinct();

    public string Evaluate(IContext<string> context)
    {
        if (context is CSharpObjectContext { HasOverrides: false } rootContext)
        {
            return $"{staticMethodName}({rootContext.Value})";
        }

        BuildBody(context, out var letClauses, out var returnClause);
        return $"(new Func<dynamic, object>({context.Value} => {{{letClauses}; return ({returnClause});}})({context.Value}))";
    }

    private string BuildBody(IContext<string> context, out string letClauses, out string returnClause)
    {
        var propFuncs = bindings
            .Select(b => b.Item1)
            .Distinct()
            .ToDictionary(p => p, p => new Func<string>(() => p));

        var cSharpObjectContext = context is CSharpObjectContext ctx
            ? ctx.WithOverrides(propFuncs)
            : new CSharpObjectContext(Monad, context.Value, propFuncs);

        letClauses = string.Join("; ", bindings.Select(b => $"var {b.Item1} = {b.Item2.Evaluate(cSharpObjectContext)}"));
        returnClause = expr.Evaluate(cSharpObjectContext);
        return $"{letClauses}; return ({returnClause});";
    }
}