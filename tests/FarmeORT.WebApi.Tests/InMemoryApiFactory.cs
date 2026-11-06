using FarmeORT.DataAccess;
using FarmeORT.IDataAccess;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FarmeORT.WebApi.Tests;

internal sealed class InMemoryApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            ApiDatabaseIsolation.BlockConnections(services);
            services.RemoveAll<IUserRepository>();
            services.RemoveAll<ISessionRepository>();
            services.RemoveAll<ISkillRepository>();
            services.RemoveAll<IPlayerSkillRepository>();
            services.RemoveAll<ITournamentRepository>();
            services.RemoveAll<IBattleRepository>();
            services.RemoveAll<IEloRuleRepository>();
            services.RemoveAll<ITransactionRunner>();
            services.RemoveAll<IAuditLogRepository>();
            services.AddSingleton<IUserRepository, InMemoryUserRepository>();
            services.AddSingleton<ISessionRepository, InMemorySessionRepository>();
            services.AddSingleton<ISkillRepository, InMemorySkillRepository>();
            services.AddSingleton<IPlayerSkillRepository, InMemoryPlayerSkillRepository>();
            services.AddSingleton<ITournamentRepository, InMemoryTournamentRepository>();
            services.AddSingleton<IBattleRepository, InMemoryBattleRepository>();
            services.AddSingleton<IEloRuleRepository>(_ =>
            {
                var rules = new InMemoryEloRuleRepository();
                rules.Add(new FarmeORT.Domain.EloRule { Name = "Estándar", KFactor = 32 });
                return rules;
            });
            services.AddScoped<ITransactionRunner, InMemoryTransactionRunner>();
            services.AddSingleton<IAuditLogRepository, InMemoryAuditLogRepository>();
        });
    }
}
