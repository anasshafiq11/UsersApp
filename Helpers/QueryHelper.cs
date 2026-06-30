using System.Linq.Expressions;
using System.Reflection;
using Users.API.Models.DTOs.Request;
using Users.API.Models.Enums;

namespace Users.API.Helpers;

public static class QueryHelper
{
    private static readonly HashSet<Type> SupportedTypes =
    [
        typeof(string),
        typeof(int), typeof(int?),
        typeof(long), typeof(long?),
        typeof(bool), typeof(bool?),
        typeof(DateTime), typeof(DateTime?),
        typeof(decimal), typeof(decimal?),
        typeof(double), typeof(double?),
        typeof(Guid), typeof(Guid?)
    ];

    private static readonly HashSet<FilterOperator> StringOnlyOperators =
    [
        FilterOperator.Contains,
        FilterOperator.StartsWith,
        FilterOperator.EndsWith
    ];

    
    private static readonly HashSet<FilterOperator> RelationalOperators =
    [
        FilterOperator.GreaterThan,
        FilterOperator.GreaterThanOrEqual,
        FilterOperator.LessThan,
        FilterOperator.LessThanOrEqual
    ];

    
    public static IQueryable<T> ApplyQuery<T>(
        IQueryable<T> query,
        QueryParameters parameters,
        IEnumerable<string> allowedColumns)
    {
        Console.WriteLine("applying query");
        var allowed = new HashSet<string>(allowedColumns, StringComparer.OrdinalIgnoreCase);

        query = ApplyFreeTextSearch(query, parameters.Search, allowed);
        query = ApplyFilters(query, parameters.Filters, allowed);
        query = ApplySorts(query, parameters.Sorts, allowed);

        return query;
    }

    public static async Task<(int TotalCount, List<T> Items)> ToPagedListAsync<T>(
        IQueryable<T> query,
        int pageNumber,
        int pageSize,
        Func<IQueryable<T>, CancellationToken, Task<int>> countAsync,
        Func<IQueryable<T>, CancellationToken, Task<List<T>>> toListAsync,
        CancellationToken ct = default)
    {
        var totalCount = await countAsync(query, ct);

        var pageQuery = query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize);

        var items = await toListAsync(pageQuery, ct);
        return (totalCount, items);
    }


    private static IQueryable<T> ApplyFreeTextSearch<T>(
        IQueryable<T> query, string? search, HashSet<string> allowedColumns)
    {
        if (string.IsNullOrWhiteSpace(search))
            return query;

        var stringProps = typeof(T)
            .GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.PropertyType == typeof(string)
                     && allowedColumns.Contains(p.Name)
                     && !RestrictedColumns.IsRestricted(p.Name))
            .ToList();

        if (stringProps.Count == 0)
            return query;

        var parameter = Expression.Parameter(typeof(T), "x");
        Expression? orBody = null;

        foreach (var prop in stringProps)
        {
            var memberAccess = Expression.Property(parameter, prop);
            var condition = QueryableExtensions.BuildContains(memberAccess, search);
            orBody = orBody is null ? condition : Expression.OrElse(orBody, condition);
        }

        if (orBody is null)
            return query;

        var lambda = Expression.Lambda<Func<T, bool>>(orBody, parameter);
        return query.Where(lambda);
    }


    private static IQueryable<T> ApplyFilters<T>(
        IQueryable<T> query, List<QueryFilter> filters, HashSet<string> allowedColumns)
    {
        if (filters is null || filters.Count == 0)
            return query;

        foreach (var filter in filters)
            query = ApplySingleFilter(query, filter, allowedColumns);

        return query;
    }

    private static IQueryable<T> ApplySingleFilter<T>(
        IQueryable<T> query, QueryFilter filter, HashSet<string> allowedColumns)
    {
        RestrictedColumns.ValidateColumn(filter.Field, allowedColumns);

        var property = GetProperty<T>(filter.Field)
            ?? throw new InvalidOperationException($"Column '{filter.Field}' does not exist on this resource.");

        if (!SupportedTypes.Contains(property.PropertyType))
            throw new InvalidOperationException(
                $"Column '{filter.Field}' has an unsupported type for filtering.");

        ValidateOperatorForType(filter.Operator, property.PropertyType, filter.Field);

        var parameter = Expression.Parameter(typeof(T), "x");
        var memberAccess = Expression.Property(parameter, property);

        Expression body = property.PropertyType == typeof(string)
            ? BuildStringFilterExpression(memberAccess, filter)
            : BuildTypedFilterExpression(memberAccess, property.PropertyType, filter);

        var lambda = Expression.Lambda<Func<T, bool>>(body, parameter);
        return query.Where(lambda);
    }

    private static Expression BuildStringFilterExpression(Expression memberAccess, QueryFilter filter)
        => filter.Operator switch
        {
            FilterOperator.Contains    => QueryableExtensions.BuildContains(memberAccess, filter.Value),
            FilterOperator.StartsWith  => QueryableExtensions.BuildStartsWith(memberAccess, filter.Value),
            FilterOperator.EndsWith    => QueryableExtensions.BuildEndsWith(memberAccess, filter.Value),
            FilterOperator.Equals      => QueryableExtensions.BuildStringEquals(memberAccess, filter.Value),
            FilterOperator.NotEquals   => QueryableExtensions.BuildStringEquals(memberAccess, filter.Value, negate: true),
            _ => throw new InvalidOperationException(
                     $"Operator '{filter.Operator}' is not supported for text columns.")
        };

    private static Expression BuildTypedFilterExpression(
        Expression memberAccess, Type propertyType, QueryFilter filter)
    {
        if (!TryConvert(filter.Value, propertyType, out var converted))
            throw new InvalidOperationException(
                $"Value '{filter.Value}' is not valid for column '{filter.Field}' of type '{propertyType.Name}'.");

        return filter.Operator switch
        {
            FilterOperator.Equals    => QueryableExtensions.BuildComparison(memberAccess, converted, propertyType, ExpressionType.Equal),
            FilterOperator.NotEquals => QueryableExtensions.BuildComparison(memberAccess, converted, propertyType, ExpressionType.NotEqual),
            FilterOperator.GreaterThan         => QueryableExtensions.BuildComparison(memberAccess, converted, propertyType, ExpressionType.GreaterThan),
            FilterOperator.GreaterThanOrEqual  => QueryableExtensions.BuildComparison(memberAccess, converted, propertyType, ExpressionType.GreaterThanOrEqual),
            FilterOperator.LessThan            => QueryableExtensions.BuildComparison(memberAccess, converted, propertyType, ExpressionType.LessThan),
            FilterOperator.LessThanOrEqual     => QueryableExtensions.BuildComparison(memberAccess, converted, propertyType, ExpressionType.LessThanOrEqual),
            _ => throw new InvalidOperationException(
                     $"Operator '{filter.Operator}' is not supported for non-text columns.")
        };
    }


    private static IQueryable<T> ApplySorts<T>(
        IQueryable<T> query, List<SortDescriptor> sorts, HashSet<string> allowedColumns)
    {
        if (sorts is null || sorts.Count == 0)
            return query;

        IOrderedQueryable<T>? ordered = null;

        foreach (var sort in sorts)
        {
            RestrictedColumns.ValidateColumn(sort.Field, allowedColumns);

            var property = GetProperty<T>(sort.Field)
                ?? throw new InvalidOperationException($"Column '{sort.Field}' does not exist on this resource.");

            if (!SupportedTypes.Contains(property.PropertyType))
                throw new InvalidOperationException(
                    $"Column '{sort.Field}' has an unsupported type for sorting.");

            var parameter = Expression.Parameter(typeof(T), "x");
            var memberAccess = Expression.Property(parameter, property);
            var keySelector = Expression.Lambda(memberAccess, parameter);

            var methodName = ordered is null
                ? (sort.Descending ? "OrderByDescending" : "OrderBy")
                : (sort.Descending ? "ThenByDescending" : "ThenBy");

            var source = ordered is null ? (IQueryable<T>)query : ordered;

            var method = typeof(Queryable).GetMethods()
                .First(m => m.Name == methodName && m.GetParameters().Length == 2)
                .MakeGenericMethod(typeof(T), property.PropertyType);

            ordered = (IOrderedQueryable<T>)method.Invoke(null, [source, keySelector])!;
        }

        return ordered ?? query;
    }


    private static void ValidateOperatorForType(FilterOperator op, Type propertyType, string field)
    {
        var isString = propertyType == typeof(string);

        if (StringOnlyOperators.Contains(op) && !isString)
            throw new InvalidOperationException(
                $"Operator '{op}' can only be used on text columns. Column '{field}' is not text.");

        if (RelationalOperators.Contains(op) && isString)
            throw new InvalidOperationException(
                $"Operator '{op}' cannot be used on text columns. Use Contains, StartsWith, EndsWith, Equals, or NotEquals on column '{field}'.");
    }

    private static PropertyInfo? GetProperty<T>(string name)
        => typeof(T).GetProperty(name, BindingFlags.IgnoreCase | BindingFlags.Public | BindingFlags.Instance);

    private static bool TryConvert(string value, Type targetType, out object? result)
    {
        result = null;
        try
        {
            var underlying = Nullable.GetUnderlyingType(targetType) ?? targetType;

            if (underlying == typeof(Guid))
            {
                result = Guid.Parse(value);
                return true;
            }

            if (underlying == typeof(DateTime))
            {
                result = DateTime.Parse(value, null, System.Globalization.DateTimeStyles.RoundtripKind);
                return true;
            }

            if (underlying == typeof(bool))
            {
                result = bool.Parse(value);
                return true;
            }

            result = Convert.ChangeType(value, underlying, System.Globalization.CultureInfo.InvariantCulture);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
