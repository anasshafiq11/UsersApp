using System.Linq.Expressions;
using System.Reflection;

namespace Users.API.Helpers;

internal static class QueryableExtensions
{
    private static readonly MethodInfo ToLowerMethod =
        typeof(string).GetMethod(nameof(string.ToLower), Type.EmptyTypes)!;

    private static readonly MethodInfo ContainsMethod =
        typeof(string).GetMethod(nameof(string.Contains), [typeof(string)])!;

    private static readonly MethodInfo StartsWithMethod =
        typeof(string).GetMethod(nameof(string.StartsWith), [typeof(string)])!;

    private static readonly MethodInfo EndsWithMethod =
        typeof(string).GetMethod(nameof(string.EndsWith), [typeof(string)])!;

   
    public static Expression BuildStringMethodCall(
        Expression memberAccess, MethodInfo method, string value)
    {
        var toLower = Expression.Call(memberAccess, ToLowerMethod);
        var call = Expression.Call(toLower, method, Expression.Constant(value.ToLower()));
        var nullCheck = Expression.NotEqual(memberAccess, Expression.Constant(null, typeof(string)));
        return Expression.AndAlso(nullCheck, call);
    }

    public static Expression BuildContains(Expression memberAccess, string value)
        => BuildStringMethodCall(memberAccess, ContainsMethod, value);

    public static Expression BuildStartsWith(Expression memberAccess, string value)
        => BuildStringMethodCall(memberAccess, StartsWithMethod, value);

    public static Expression BuildEndsWith(Expression memberAccess, string value)
        => BuildStringMethodCall(memberAccess, EndsWithMethod, value);

    /// <summary>Builds a case-insensitive string equality comparison.</summary>
    public static Expression BuildStringEquals(Expression memberAccess, string value, bool negate = false)
    {
        var toLower = Expression.Call(memberAccess, ToLowerMethod);
        var comparison = Expression.Equal(toLower, Expression.Constant(value.ToLower()));
        var nullCheck = Expression.NotEqual(memberAccess, Expression.Constant(null, typeof(string)));
        var guarded = Expression.AndAlso(nullCheck, comparison);
        return negate ? Expression.Not(guarded) : guarded;
    }

    /// <summary>Builds a strongly-typed comparison (==, !=, &gt;, &gt;=, &lt;, &lt;=) for non-string types.</summary>
    public static Expression BuildComparison(
        Expression memberAccess, object? convertedValue, Type propertyType, ExpressionType comparisonType)
    {
        var constant = Expression.Constant(convertedValue, propertyType);
        return Expression.MakeBinary(comparisonType, memberAccess, constant);
    }
}
