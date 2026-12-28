using System;
using NUnit.Framework;
using VCEL.CSharp;
using VCEL.CSharp.CodeGen;

namespace VCEL.Test;

public class CSharpMemberDependencyTests
{
    public sealed class Row
    {
        public object? Code { get; set; }
    }

    [TestCase("!(Code in {'A', 'B'})", "A", false)]
    [TestCase("!(Code in {'A', 'B'})", "C", true)]
    [TestCase("!(Code in {1, 2})", 1d, false)]
    [TestCase("!(Code in {1, 2})", 3d, true)]
    [TestCase("match | !(Code in {'A', 'B'}) = 'other' | otherwise Code", "A", "A")]
    [TestCase("match | !(Code in {'A', 'B'}) = 'other' | otherwise Code", "C", "other")]
    [TestCase("let flag = (Code in {'A', 'B'}) in flag ? 'yes' : 'no'", "A", "yes")]
    [TestCase("let flag = (Code in {'A', 'B'}) in flag ? 'yes' : 'no'", "C", "no")]
    [TestCase("let label = 'hit' in (Code in {'A', 'B'} ? label : 'miss')", "A", "hit")]
    [TestCase("let label = 'hit' in (Code in {'A', 'B'} ? label : 'miss')", "C", "miss")]
    [TestCase("pow(Code in {'A', 'B'} ? 2 : 3, 2)", "A", 4d)]
    [TestCase("pow(Code in {'A', 'B'} ? 2 : 3, 2)", "C", 9d)]
    [TestCase("pow(2, Code in {'A', 'B'} ? 2 : 3)", "A", 4d)]
    [TestCase("pow(2, Code in {'A', 'B'} ? 2 : 3)", "C", 8d)]
    [TestCase("substring(Code in {'A', 'B'} ? 'alpha' : 'beta', 0, 2)", "A", "al")]
    [TestCase("substring(Code in {'A', 'B'} ? 'alpha' : 'beta', 0, 2)", "C", "be")]
    public void WrapperExpressionsPreserveMemberDependenciesAndCompile(
        string exprText,
        object? codeValue,
        object? expected)
    {
        var parsed = CSharpExpression.ParseMethodWithMembers(exprText);
        Assert.That(
            parsed.Success,
            Is.True,
            () => string.Join(Environment.NewLine, parsed.ParseErrors));

        var result = parsed.Expression.Evaluate(new Row { Code = codeValue });
        Assert.That(result, Is.EqualTo(expected));
    }
}
