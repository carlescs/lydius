using System.Data.Common;

namespace VulnerableApp.Data;

public sealed class OrderRepository(DbConnection connection)
{
    private const string Table = "orders";

    public DbDataReader FindByCustomer(string customer)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM orders WHERE customer = '" + customer + "'";
        return command.ExecuteReader();
    }

    public DbDataReader FindByStatus(string status)
    {
        var sql = $"SELECT * FROM {Table} WHERE status = '{status}'";
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        return command.ExecuteReader();
    }

    // Safe: constant SQL and a parameter.
    public DbDataReader FindById(int id)
    {
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM " + Table + " WHERE id = @id";
        var parameter = command.CreateParameter();
        parameter.ParameterName = "@id";
        parameter.Value = id;
        command.Parameters.Add(parameter);
        return command.ExecuteReader();
    }
}
