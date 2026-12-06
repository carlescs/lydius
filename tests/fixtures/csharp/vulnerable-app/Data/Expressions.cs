using System.Data;

namespace VulnerableApp.Data;

public static class Expressions
{
    public static object EvaluateFilter(DataTable table, string column, string minimum) =>
        table.Compute($"SUM({column})", $"Amount >= {minimum}");

    // Safe: constant expression and filter.
    public static object SumAll(DataTable table) =>
        table.Compute("SUM(Amount)", "Active = true");
}
