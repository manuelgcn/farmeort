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

// Orígenes en configuración para cambiarlos sin recompilar (p. ej. la IP del laboratorio en la defensa).
builder.Services.AddCors(options => options.AddDefaultPolicy(policy => policy
    .WithOrigins(builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [])
    .AllowAnyHeader()
    .AllowAnyMethod()));

builder.Services.AddDbContext<FarmeORTContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("FarmeORT")));

builder.Services.AddScoped<ISkillRepository, SkillRepository>();
builder.Services.AddScoped<ISkillService, SkillService>();
builder.Services.AddScoped<ISkillImportService, SkillImportService>();
builder.Services.AddScoped<IAuditLogRepository, AuditLogRepository>();
builder.Services.AddScoped<IAuditLogService, AuditLogService>();
builder.Services.AddScoped<ITransactionRunner, TransactionRunner>();
builder.Services.AddScoped<IAuditLogger, AuditLogger>();
builder.Services.AddScoped<IPlayerSkillRepository, PlayerSkillRepository>();
builder.Services.AddScoped<IPlayerSkillService, PlayerSkillService>();
builder.Services.AddSingleton<IEloCalculator, StandardEloCalculator>();
builder.Services.AddScoped<IEloRuleRepository, EloRuleRepository>();
builder.Services.AddScoped<IEloRuleService, EloRuleService>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IBattleRepository, BattleRepository>();
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddSingleton<IPasswordHasher, IdentityPasswordHasher>();
builder.Services.AddScoped<ISessionRepository, SessionRepository>();
builder.Services.AddScoped<ISessionService, SessionService>();
builder.Services.AddScoped<ITournamentRepository, TournamentRepository>();
builder.Services.AddScoped<ITournamentService, TournamentService>();
builder.Services.AddScoped<IRegistrationService, RegistrationService>();
builder.Services.AddScoped<IRoundService, RoundService>();
builder.Services.AddScoped<IBattleService, BattleService>();
builder.Services.AddScoped<IRankingService, RankingService>();
builder.Services.AddScoped<IRankingStatisticsProvider, RankingStatisticsProvider>();
builder.Services.AddSingleton<IPairingStrategy, EloPairingStrategy>();
builder.Services.AddSingleton<IBattleFactory, BattleFactory>();
builder.Services.AddSingleton<IRandomChoice, RandomChoice>();
builder.Services.AddSingleton(TimeProvider.System);
// Relativa a la carpeta de la aplicación y no al directorio de trabajo, que en IIS es otro.
builder.Services.AddSingleton<ISkillImporterProvider>(new PluginSkillImporterProvider(
    Path.Combine(AppContext.BaseDirectory, builder.Configuration["Plugins:Path"] ?? "Plugins")));

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    AdministratorBootstrap.Seed(scope.ServiceProvider.GetRequiredService<IUserRepository>(), scope.ServiceProvider.GetRequiredService<IUserService>());
}

// Configure the HTTP request pipeline.

// Antes de la redirección: un preflight que recibe un 307 falla en el navegador.
app.UseCors();

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();

[System.Diagnostics.CodeAnalysis.ExcludeFromCodeCoverage]
public partial class Program;