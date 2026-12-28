using System;
using VCEL.Core.Helper;

namespace VCEL.CSharp;

// When changing the name or signature of any functions in this class, you need to find its usage by searching by text
// They are used in code-gen csharp code so won't show up in normal 'usage' list in your IDE
public static class CSharpHelper
{
    public static bool Matches(object? value, object? pattern)
    {
        return value is string input && pattern is string regexPattern
            && (RegexHelper.CreateRegexPattern(regexPattern)?.IsMatch(input) ?? false);
    }

    public static bool IsBetween<T>(T item, T start, T end)
    {
        return UpCastCompare(item, start, ">=") && UpCastCompare(item, end, "<=");
    }

    public static bool IsNumber(object value)
    {
        return value is sbyte
               || value is byte
               || value is short
               || value is ushort
               || value is int
               || value is uint
               || value is long
               || value is ulong
               || value is float
               || value is double
               || value is decimal;
    }

    public static bool UpCastCompare(object? l, object? r, string opName)
        => l is IComparable && r is IComparable
            && UpCastExtensions.TryCompare(l, r, out var comparison)
            && EvaluateComparison(comparison, opName);

    public static bool UpCastCompare(object? l, int r, string opName)
        => UpCastExtensions.TryCompare(l, r, out var comparison)
            && EvaluateComparison(comparison, opName);

    public static bool UpCastCompare(object? l, long r, string opName)
        => UpCastExtensions.TryCompare(l, r, out var comparison)
            && EvaluateComparison(comparison, opName);

    public static bool UpCastCompare(object? l, float r, string opName)
        => UpCastExtensions.TryCompare(l, r, out var comparison)
            && EvaluateComparison(comparison, opName);

    public static bool UpCastCompare(object? l, double r, string opName)
        => UpCastExtensions.TryCompare(l, r, out var comparison)
            && EvaluateComparison(comparison, opName);

    private static bool EvaluateComparison(int comparison, string opName)
        => opName switch
        {
            ">" => comparison > 0,
            ">=" => comparison >= 0,
            "<" => comparison < 0,
            "<=" => comparison <= 0,
            _ => false
        };
}