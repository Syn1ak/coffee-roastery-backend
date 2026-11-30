using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

namespace Shop.Api.HealthChecks;

public class DatabaseHealthCheck : IHealthCheck
{
    private readonly NpgsqlDataSource _dataSource;

    public DatabaseHealthCheck(NpgsqlDataSource dataSource)
    {
        _dataSource = dataSource;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            await using NpgsqlCommand command = _dataSource.CreateCommand("SELECT 1");
            await command.ExecuteScalarAsync(cancellationToken);

            return HealthCheckResult.Healthy("Postgres reachable");
        }
        catch (NpgsqlException e)
        {
            return HealthCheckResult.Unhealthy("Postgres unreachable", e);
        }
    }
}
