namespace Users.API.Helpers;

public static class RestrictedColumns
{
   
    public static readonly HashSet<string> Blocked = new(StringComparer.OrdinalIgnoreCase)
    {
        "passwordhash",
        "password",
        "passwordsalt",
        "securitystamp",
        "concurrencystamp",
        "emailconfirmationtoken",
        "passwordresettoken",
        "passwordresettokenexpiry",

        "normalizedemail",
        "normalizedusername",
        "lockoutenabled",
        "lockoutend",
        "accessfailedcount",
        "twofactorenabled",
        "phonenumberconfirmed",
        "emailconfirmed",

        "token",
        "refreshtoken",
        "apikey",
        "secret",
        "hash",
        "salt"
    };

    public static bool IsRestricted(string? columnName)
        => !string.IsNullOrWhiteSpace(columnName) && Blocked.Contains(columnName);


  
    public static void ThrowIfRestricted(params string?[] columnNames)
    {
        foreach (var col in columnNames)
        {
            if (IsRestricted(col))
                throw new InvalidOperationException(
                    $"Access to column '{col}' is restricted for security reasons.");
        }
    }

    //  Validates that a column both exists on the entity's allowed list 
    public static void ValidateColumn(string columnName, IReadOnlySet<string> allowedColumns)
    {
        Console.WriteLine("Validate Column is being called!!!!");
        if (string.IsNullOrWhiteSpace(columnName))
            throw new InvalidOperationException("A column name must be supplied.");

        ThrowIfRestricted(columnName);

        if (!allowedColumns.Contains(columnName))
            throw new InvalidOperationException(
                $"Column '{columnName}' is not available for querying on this resource.");
    }
}
