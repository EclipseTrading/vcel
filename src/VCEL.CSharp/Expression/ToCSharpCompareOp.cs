using System.Globalization;
using VCEL.Core.Expression.Impl;
using VCEL.Monad;

namespace VCEL.CSharp.Expression;

internal class ToCSharpCompareOp : BinaryExprBase<string>
{
    private readonly string opName;

    public ToCSharpCompareOp(
        string opName,
        IMonad<string> monad,
        IExpression<string> left,
        IExpression<string> right)
        : base(monad, left, right)
    {
        this.opName = opName;
    }

    public override string Evaluate(object? lv, object? rv)
    {
        return $@"(CSharpHelper.UpCastCompare({lv}, {rv}, ""{opName}""))";
    }

    internal string EvaluateCondition(IContext<string> context)
    {
        var leftCode = Left is ToCSharpPropertyOp leftProp && leftProp.TryGetRawValue(context, out var rawLeft)
            ? $"(object)({rawLeft})"
            : $"(object)({Left.Evaluate(context)})";

        if (IsNumericLiteral(Right, context, out var rightLiteral))
        {
            return $@"(CSharpHelper.UpCastCompare({leftCode}, {rightLiteral}, ""{opName}""))";
        }

        var rightCode = Right is ToCSharpPropertyOp rightProp && rightProp.TryGetRawValue(context, out var rawRight)
            ? $"(object)({rawRight})"
            : $"(object)({Right.Evaluate(context)})";

        return $@"(CSharpHelper.UpCastCompare({leftCode}, {rightCode}, ""{opName}""))";
    }

    private static bool IsNumericLiteral(IExpression<string> expression, IContext<string> context, out string code)
    {
        if (expression is ToCSharpStringOp or IntExpr<string> or LongExpr<string>)
        {
            var candidate = expression.Evaluate(context);
            if (double.TryParse(candidate.TrimEnd('f', 'F', 'l', 'L'),
                    NumberStyles.Float, CultureInfo.InvariantCulture, out _))
            {
                code = candidate;
                return true;
            }
        }

        code = "";
        return false;
    }
}