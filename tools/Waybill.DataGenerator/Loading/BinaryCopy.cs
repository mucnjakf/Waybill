using Npgsql;

namespace Waybill.DataGenerator.Loading;

/// <summary>PostgreSQL's binary <c>COPY</c>, the fastest way to load many rows.</summary>
internal static class BinaryCopy
{
    extension(NpgsqlConnection connection)
    {
        /// <param name="schema">The schema of the table.</param>
        /// <param name="tableAndColumns">The table, and its columns in the order they are written.</param>
        /// <param name="items">One item per row.</param>
        /// <param name="writeRow">Writes the columns of one row.</param>
        /// <param name="cancellationToken">Cancels the copy.</param>
        public async Task CopyAsync<T>(
            string schema,
            string tableAndColumns,
            IEnumerable<T> items,
            Func<NpgsqlBinaryImporter, T, CancellationToken, Task> writeRow,
            CancellationToken cancellationToken
        )
        {
            await using var importer = await connection.BeginBinaryImportAsync(
                $"COPY {schema}.{tableAndColumns} FROM STDIN (FORMAT BINARY)",
                cancellationToken
            );
            foreach (var item in items)
            {
                await importer.StartRowAsync(cancellationToken);
                await writeRow(importer, item, cancellationToken);
            }

            await importer.CompleteAsync(cancellationToken);
        }
    }
}
