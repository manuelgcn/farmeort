using System.Data.Common;

using FarmeORT.DataAccess;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FarmeORT.WebApi.Tests;

internal static class ApiDatabaseIsolation
{
    public static void BlockConnections(IServiceCollection services)
    {
        services.RemoveAll<FarmeORTContext>();
        services.RemoveAll<DbContextOptions<FarmeORTContext>>();
        services.RemoveAll<IDbContextOptionsConfiguration<FarmeORTContext>>();
        services.AddDbContext<FarmeORTContext>(options => options
            .UseSqlServer("Server=127.0.0.1,1;Database=ApiTestsConnectionBlocked;Integrated Security=true;Connect Timeout=1")
            .AddInterceptors(new RejectDatabaseConnections()));
    }

    private sealed class RejectDatabaseConnections : DbConnectionInterceptor
    {
        public override InterceptionResult ConnectionOpening(DbConnection connection, ConnectionEventData eventData, InterceptionResult result) =>
            throw new InvalidOperationException("Los tests API en memoria no pueden abrir conexiones de base de datos.");

        public override ValueTask<InterceptionResult> ConnectionOpeningAsync(
            DbConnection connection, ConnectionEventData eventData, InterceptionResult result, CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Los tests API en memoria no pueden abrir conexiones de base de datos.");
    }
}