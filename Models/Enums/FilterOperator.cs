namespace Users.API.Models.Enums;

/// <summary>
/// Supported comparison operators for generic query filters.
/// Each operator maps to a LINQ expression at runtime.
/// </summary>
public enum FilterOperator
{
    /// <summary>string.Contains(value) — case-insensitive substring match.</summary>
    Contains,

    /// <summary>Exact equality — case-insensitive for strings.</summary>
    Equals,

    /// <summary>string.StartsWith(value) — case-insensitive.</summary>
    StartsWith,

    /// <summary>string.EndsWith(value) — case-insensitive.</summary>
    EndsWith,

    /// <summary>property &gt; value — numeric / DateTime only.</summary>
    GreaterThan,

    /// <summary>property &gt;= value — numeric / DateTime only.</summary>
    GreaterThanOrEqual,

    /// <summary>property &lt; value — numeric / DateTime only.</summary>
    LessThan,

    /// <summary>property &lt;= value — numeric / DateTime only.</summary>
    LessThanOrEqual,

    /// <summary>Logical NOT of Equals.</summary>
    NotEquals
}
