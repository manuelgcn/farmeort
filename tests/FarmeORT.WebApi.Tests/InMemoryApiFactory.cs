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
            services.RemoveAll<IUserRepository>();
            services.RemoveAll<ISessionRepository>();
            services.RemoveAll<ISkillRepository>();
            services.RemoveAll<IPlayerSkillRepository>();
            services.AddSingleton<IUserRepository, InMemoryUserRepository>();
            services.AddSingleton<ISessionRepository, InMemorySessionRepository>();
            services.AddSingleton<ISkillRepository, InMemorySkillRepository>();
            services.AddSingleton<IPlayerSkillRepository, InMemoryPlayerSkillRepository>();
        });
    }
}