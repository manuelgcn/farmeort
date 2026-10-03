using System.Text.Json.Serialization;

using FarmeORT.BusinessLogic;
using FarmeORT.DataAccess;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;
using FarmeORT.WebApi.Bootstrap;
using FarmeORT.WebApi.Filters;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers(options => options.Filters.Add<ExceptionFilter>())
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
    .ConfigureApiBehaviorOptions(options =>
        options.InvalidModelStateResponseFactory = InvalidModelStateResponse.Create);

builder.Services.AddSingleton<ISkillRepository, InMemorySkillRepository>();
builder.Services.AddScoped<ISkillService, SkillService>();
builder.Services.AddSingleton<IPlayerSkillRepository, InMemoryPlayerSkillRepository>();
builder.Services.AddScoped<IPlayerSkillService, PlayerSkillService>();
builder.Services.AddSingleton<IEloCalculator, StandardEloCalculator>();
builder.Services.AddSingleton<IUserRepository, InMemoryUserRepository>();
builder.Services.AddScoped<IUserService, PlayerRegistrationService>();
builder.Services.AddSingleton<ISessionRepository, InMemorySessionRepository>();
builder.Services.AddScoped<ISessionService, SessionService>();
builder.Services.AddSingleton<ITournamentRepository, InMemoryTournamentRepository>();
builder.Services.AddScoped<ITournamentService, TournamentService>();
builder.Services.AddSingleton<IPlayerSkillRepository, InMemoryPlayerSkillRepository>();

var app = builder.Build();

InMemoryAdministratorBootstrap.Seed(app.Services.GetRequiredService<IUserRepository>());

// Configure the HTTP request pipeline.

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();

[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public partial class Program;