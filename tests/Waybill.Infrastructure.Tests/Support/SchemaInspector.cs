using Npgsql;

namespace Waybill.Infrastructure.Tests.Support;

/// <summary>Reads what a database holds, independent of any context's model.</summary>
internal static class SchemaInspector
{
    /// <summary>Every table of the given name, as <c>schema.table</c>, in any schema.</summary>
    public static Task<List<string>> TablesNamedAsync(
        string connectionString,
        string table,
        CancellationToken cancellationToken
    ) =>
        QueryAsync(
            connectionString,
            """
            SELECT table_schema || '.' || table_name
            FROM information_schema.tables
            WHERE table_name = @table
            ORDER BY 1
            """,
            cancellationToken,
            new NpgsqlParameter("table", table)
        );

    /// <summary>Every table in a schema, as <c>schema.table</c>.</summary>
    public static Task<List<string>> TablesInSchemaAsync(
        string connectionString,
        string schema,
        CancellationToken cancellationToken
    ) =>
        QueryAsync(
            connectionString,
            """
            SELECT table_schema || '.' || table_name
            FROM information_schema.tables
            WHERE table_schema = @schema
            ORDER BY 1
            """,
            cancellationToken,
            new NpgsqlParameter("schema", schema)
        );

    /// <summary>The columns of a table, in order, then its constraints and its indexes.</summary>
    public static Task<List<string>> DescribeTableAsync(
        string connectionString,
        string schema,
        string table,
        CancellationToken cancellationToken
    ) =>
        QueryAsync(
            connectionString,
            """
            SELECT description FROM (
                SELECT 1 AS part, ordinal_position AS position,
                    concat_ws(' ', column_name, data_type, numeric_precision, numeric_scale, is_nullable)
                        AS description
                FROM information_schema.columns
                WHERE table_schema = @schema AND table_name = @table
                UNION ALL
                SELECT 2, 0, conname || ' ' || pg_get_constraintdef(oid)
                FROM pg_constraint
                WHERE conrelid = to_regclass(@schema || '.' || @table)
                UNION ALL
                SELECT 3, 0, indexdef
                FROM pg_indexes
                WHERE schemaname = @schema AND tablename = @table
            ) AS definition
            ORDER BY part, position, description
            """,
            cancellationToken,
            new NpgsqlParameter("schema", schema),
            new NpgsqlParameter("table", table)
        );

    private static async Task<List<string>> QueryAsync(
        string connectionString,
        string sql,
        CancellationToken cancellationToken,
        params NpgsqlParameter[] parameters
    )
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var command = new NpgsqlCommand(sql, connection);
        command.Parameters.AddRange(parameters);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        var rows = new List<string>();
        while (await reader.ReadAsync(cancellationToken))
        {
            rows.Add(reader.GetString(0));
        }
        return rows;
    }
}
