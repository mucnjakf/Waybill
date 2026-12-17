using Npgsql;
using NpgsqlTypes;

namespace Waybill.DataGenerator.Loading;

internal static class BinaryImporterExtensions
{
    extension(NpgsqlBinaryImporter importer)
    {
        public Task WriteNullableAsync<T>(
            T? value,
            NpgsqlDbType type,
            CancellationToken cancellationToken
        )
            where T : class =>
            value is null
                ? importer.WriteNullAsync(cancellationToken)
                : importer.WriteAsync(value, type, cancellationToken);

        public Task WriteNullableAsync<T>(
            T? value,
            NpgsqlDbType type,
            CancellationToken cancellationToken
        )
            where T : struct =>
            value is { } present
                ? importer.WriteAsync(present, type, cancellationToken)
                : importer.WriteNullAsync(cancellationToken);
    }
}
