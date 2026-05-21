using Dapper;
using Npgsql;

namespace PromptDbApi.Services;

public sealed class DatabaseInitializer
{
    private readonly string _connectionString;

    public DatabaseInitializer(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        _connectionString = connectionString;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        await using var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await connection.ExecuteAsync(MetadataSql);
    }

    private const string MetadataSql =
        """
        create table if not exists tenants (
            id text primary key,
            name text not null,
            created_at timestamptz not null default now()
        );

        create table if not exists datasets (
            id text primary key,
            tenant_id text not null references tenants(id),
            name text not null,
            status text not null,
            source_file_name text,
            created_at timestamptz not null default now()
        );

        create table if not exists dataset_tables (
            id text primary key,
            dataset_id text not null references datasets(id) on delete cascade,
            display_name text not null,
            physical_name text not null unique
        );

        create table if not exists dataset_columns (
            id text primary key,
            table_id text not null references dataset_tables(id) on delete cascade,
            display_name text not null,
            physical_name text not null,
            data_type text not null,
            is_nullable boolean not null,
            ordinal integer not null,
            unique (table_id, physical_name)
        );

        create table if not exists import_jobs (
            id text primary key,
            dataset_id text references datasets(id) on delete cascade,
            tenant_id text not null references tenants(id),
            status text not null,
            message text,
            created_at timestamptz not null default now(),
            completed_at timestamptz
        );

        create table if not exists prompt_logs (
            id text primary key,
            tenant_id text not null references tenants(id),
            dataset_id text not null references datasets(id) on delete cascade,
            question text not null,
            created_at timestamptz not null default now()
        );

        create table if not exists query_logs (
            id text primary key,
            tenant_id text not null references tenants(id),
            dataset_id text not null references datasets(id) on delete cascade,
            prompt_log_id text references prompt_logs(id),
            sql text,
            status text not null,
            message text,
            duration_ms integer,
            created_at timestamptz not null default now()
        );
        """;
}
