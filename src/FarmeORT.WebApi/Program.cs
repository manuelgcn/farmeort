using System.Text.Json.Serialization;

using FarmeORT.BusinessLogic;
using FarmeORT.DataAccess;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;
using FarmeORT.WebApi.Bootstrap;
using FarmeORT.WebApi.Filters;

using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers(options => options.Filters.Add<ExceptionFilter>())
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
    .ConfigureApiBehaviorOptions(options =>
        options.InvalidModelStateResponseFactory = InvalidModelStateResponse.Create);

builder.Services.AddDbContext<FarmeORTContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("FarmeORT")));

builder.Services.AddSingleton<ISkillRepository, InMemorySkillRepository>();
builder.Services.AddScoped<ISkillService, SkillService>();
// En memoria hasta que ISkillRepository use EF: PlayerSkills tiene FK a Skills y esa tabla todavía está vacía.
builder.Services.AddSingleton<IPlayerSkillRepository, InMemoryPlayerSkillRepository>();
builder.Services.AddScoped<IPlayerSkillService, PlayerSkillService>();
builder.Services.AddSingleton<IEloCalculator, StandardEloCalculator>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddSingleton<IBattleRepository, InMemoryBattleRepository>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<ISessionRepository, SessionRepository>();
builder.Services.AddScoped<ISessionService, SessionService>();
builder.Services.AddSingleton<ITournamentRepository, InMemoryTournamentRepository>();
builder.Services.AddScoped<ITournamentService, TournamentService>();
builder.Services.AddScoped<IRegistrationService, RegistrationService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    AdministratorBootstrap.Seed(scope.ServiceProvider.GetRequiredService<IUserRepository>());
}

// Configure the HTTP request pipeline.

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();

[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public partial class Program;