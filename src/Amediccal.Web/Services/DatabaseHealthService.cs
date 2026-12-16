using Amediccal.Web.Data;
using Amediccal.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace Amediccal.Web.Services;

public sealed class DatabaseHealthService : IDatabaseHealthService
{
    private readonly IConfiguration _configuration;
    private readonly IServiceProvider _services;

    public DatabaseHealthService(
        IConfiguration configuration,
        IServiceProvider services)
    {
        _configuration = configuration;
        _services = services;
    }

    public async Task<DatabaseHealthStatus> CheckAsync(
        CancellationToken cancellationToken = default)
    {
        var connectionString = _configuration.GetConnectionString("Amediccal");
        var password = _configuration["MSSQL_SA_PASSWORD"];

        if (string.IsNullOrWhiteSpace(connectionString) &&
            string.IsNullOrWhiteSpace(password))
        {
            return new DatabaseHealthStatus(
                false,
                false,
                "AmediccalDB no esta configurada.");
        }

        using var scope = _services.CreateScope();
        var dbContext = scope.ServiceProvider.GetService<AmediccalDbContext>();

        if (dbContext is null)
        {
            return new DatabaseHealthStatus(
                false,
                false,
                "No hay un contexto de base de datos configurado.");
        }

        try
        {
            var isConnected = await dbContext.Database.CanConnectAsync(cancellationToken);
            return new DatabaseHealthStatus(
                true,
                isConnected,
                isConnected
                    ? "Conexion a AmediccalDB establecida."
                    : "No fue posible establecer conexion con AmediccalDB.");
        }
        catch (Exception exception)
        {
            return new DatabaseHealthStatus(
                true,
                false,
                $"No fue posible consultar AmediccalDB: {exception.GetType().Name}");
        }
    }
}
