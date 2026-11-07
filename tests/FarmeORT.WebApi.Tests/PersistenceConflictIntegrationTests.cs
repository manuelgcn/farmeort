using System.Data.Common;
using System.Net;
using System.Net.Http.Json;

using FarmeORT.DataAccess;
using FarmeORT.Domain;
using FarmeORT.Models;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FarmeORT.WebApi.Tests;

[TestClass]
public sealed class PersistenceConflictIntegrationTests
{
    [TestMethod]
    public async Task StaleTournamentReturns409AndRollsBackCancellation()
    {
        using var factory = new SqliteApiFactory();
        using var client = factory.CreateClient();
        var data = Seed(factory, start: false);
        Guid winningToken = default;
        factory.BeforeBegin = () =>
        {
            using var competing = factory.NewContext();
            var repository = new TournamentRepository(competing);
            var current = repository.GetById(data.TournamentId)!;
            current.Name = "Nombre concurrente";
            repository.Update(current);
            winningToken = current.ConcurrencyToken;
        };

        using var response = await Send(client, HttpMethod.Patch, $"/api/v1/tournaments/{data.TournamentId}",
            "AdminToken", new { status = "Cancelled" });

        await AssertError(response, 409, "ConcurrentModification");
        using var read = factory.NewContext();
        var saved = new TournamentRepository(read).GetById(data.TournamentId)!;
        Assert.AreEqual(TournamentStatus.Open, saved.Status);
        Assert.AreEqual("Nombre concurrente", saved.Name);
        Assert.AreEqual(winningToken, saved.ConcurrencyToken);
        Assert.IsEmpty(read.AuditLogs.ToList());
        Assert.IsTrue(saved.Registrations.All(r => r.Status == RegistrationStatus.Accepted));
    }

    [TestMethod]
    public async Task StalePlayerEloReturns409AndPersistsNoVerdictOrElimination()
    {
        using var factory = new SqliteApiFactory();
        using var client = factory.CreateClient();
        var data = Seed(factory, start: true);
        factory.BeforeSave = _ =>
        {
            using var competing = factory.NewContext();
            var repository = new UserRepository(competing);
            var current = repository.GetById(data.PlayerId)!;
            current.Elo = 1300;
            repository.Update(current);
        };

        using var response = await Send(client, HttpMethod.Post, $"/api/v1/battles/{data.BattleId}/verdict",
            "OrganizerToken", new { winnerId = data.PlayerId, comment = "Ganó por su demostración de aura." });

        await AssertError(response, 409, "ConcurrentModification");
        using var read = factory.NewContext();
        var saved = new TournamentRepository(read).GetById(data.TournamentId)!;
        Assert.AreEqual(data.Token, saved.ConcurrencyToken);
        var battle = saved.GetRounds().Single().Battles.Single(b => b.Id == data.BattleId);
        Assert.AreEqual(BattleStatus.Pending, battle.Status);
        Assert.IsNull(battle.Winner);
        Assert.IsNull(battle.VerdictComment);
        Assert.IsNull(battle.FinishedAt);
        Assert.IsTrue(saved.Registrations.All(r => r.Status == RegistrationStatus.Accepted));
        Assert.IsTrue(battle.Participants.All(p => p.EloBefore == 1200 && p.EloAfter == null));
        Assert.AreEqual(1300, read.Users.Single(u => u.Id == data.PlayerId).Elo);
        Assert.AreEqual(1200, read.Users.Single(u => u.Id == data.RivalId).Elo);
    }

    [TestMethod]
    public async Task DatabaseAcceptedDuplicateReturns409AndLeavesOnlyOneRegistration()
    {
        using var factory = new SqliteApiFactory();
        using var client = factory.CreateClient();
        var data = Seed(factory, start: false, registrations: false);
        factory.BeforeSave = _ =>
        {
            using var competing = factory.NewContext();
            var tournament = new TournamentRepository(competing).GetById(data.TournamentId)!;
            tournament.Register(competing.Users.Single(u => u.Id == data.PlayerId), []);
            // No avanza el token del torneo: fuerza el rechazo por el índice, no por versión.
            competing.SaveChanges();
        };

        using var response = await Send(client, HttpMethod.Post,
            $"/api/v1/tournaments/{data.TournamentId}/registrations", "PlayerToken");

        await AssertError(response, 409, "PlayerAlreadyRegistered");
        using var read = factory.NewContext();
        var saved = new TournamentRepository(read).GetById(data.TournamentId)!;
        Assert.AreEqual(data.Token, saved.ConcurrencyToken);
        Assert.HasCount(1, saved.Registrations);
        Assert.AreEqual(data.PlayerId, saved.Registrations.Single().Player.Id);
        Assert.AreEqual(RegistrationStatus.Accepted, saved.Registrations.Single().Status);
        Assert.AreEqual(1, read.Registrations.Count());
    }

    [TestMethod]
    public async Task UnrelatedForeignKeyFailureRemains500AndRollsBackChanges()
    {
        using var factory = new SqliteApiFactory();
        using var client = factory.CreateClient();
        var data = Seed(factory, start: false);
        factory.BeforeSave = context =>
            context.Tournaments.Local.Single(t => t.Id == data.TournamentId).OrganizerId = int.MaxValue;

        using var response = await Send(client, HttpMethod.Patch, $"/api/v1/tournaments/{data.TournamentId}",
            "AdminToken", new { status = "Cancelled" });

        await AssertError(response, 500, "InternalServerError");
        using var read = factory.NewContext();
        var saved = new TournamentRepository(read).GetById(data.TournamentId)!;
        Assert.AreEqual(data.Token, saved.ConcurrencyToken);
        Assert.AreEqual(TournamentStatus.Open, saved.Status);
        Assert.AreNotEqual(int.MaxValue, saved.OrganizerId);
        Assert.IsTrue(saved.Registrations.All(r => r.Status == RegistrationStatus.Accepted));
    }

    private static async Task AssertError(HttpResponseMessage response, int status, string error)
    {
        Assert.AreEqual((HttpStatusCode)status, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.IsNotNull(body);
        Assert.AreEqual(status, body.Status);
        Assert.AreEqual(error, body.Error);
        Assert.IsEmpty(body.Details);
        var expected = error switch
        {
            "ConcurrentModification" => "Los datos cambiaron mientras se procesaba la solicitud. Recargue los datos y vuelva a intentarlo.",
            "PlayerAlreadyRegistered" => "El jugador ya tiene una inscripción aceptada en el torneo.",
            _ => "Ocurrió un error inesperado.",
        };
        Assert.AreEqual(expected, body.Message);
    }

    private static async Task<HttpResponseMessage> Send(HttpClient client, HttpMethod method, string url, string token, object? body = null)
    {
        using var request = new HttpRequestMessage(method, url) { Content = body is null ? null : JsonContent.Create(body) };
        request.Headers.TryAddWithoutValidation("Authorization", token);
        return await client.SendAsync(request);
    }

    private static SeedData Seed(SqliteApiFactory factory, bool start, bool registrations = true)
    {
        using var context = factory.NewContext();
        var admin = context.Users.Single(u => u.Role == Role.Administrator);
        var organizer = context.Users.Single(u => u.Role == Role.Organizer);
        var players = Enumerable.Range(0, 4).Select(i => new User("Ana", "Prueba", $"player{i}@example.com",
            $"Player{i}", "TestPassword#123", new DateTime(1995, 5, 10), Role.Player)).ToArray();
        context.AddRange(players);
        context.SaveChanges();
        context.AddRange(new Session("AdminToken", admin), new Session("OrganizerToken", organizer), new Session("PlayerToken", players[0]));
        context.SaveChanges();
        var tournament = new Tournament
        {
            Code = "AURA2026",
            Name = "Copa del Aura",
            Description = "Torneo para verificar conflictos HTTP.",
            Capacity = 4,
            OrganizerId = organizer.Id,
            EloRuleId = 1,
        };
        var today = DateOnly.FromDateTime(DateTime.Today);
        tournament.SetDates(today, today.AddDays(7));
        if (registrations)
        {
            foreach (var player in players)
            {
                tournament.Register(player, []);
            }
        }

        var repository = new TournamentRepository(context);
        repository.Add(tournament);
        var battleId = 0;
        if (start)
        {
            var entries = tournament.Registrations;
            var battle = new Battle(entries[0], entries[1], firstPlaysFirst: true);
            tournament.Start([battle, new Battle(entries[2], entries[3], firstPlaysFirst: true)]);
            repository.Update(tournament);
            battleId = battle.Id;
        }

        return new SeedData(tournament.Id, battleId, players[0].Id, players[1].Id, tournament.ConcurrencyToken);
    }

    private sealed record SeedData(int TournamentId, int BattleId, int PlayerId, int RivalId, Guid Token);

    private sealed class SqliteApiFactory : WebApplicationFactory<Program>
    {
        private readonly SqliteConnection connection = new("Data Source=:memory:");

        public SqliteApiFactory()
        {
            connection.Open();
            using var context = NewContext();
            context.Database.EnsureCreated();
        }

        public Action<FarmeORTContext>? BeforeSave { get; set; }
        public Action? BeforeBegin { get; set; }

        public FarmeORTContext NewContext() => new(new DbContextOptionsBuilder<FarmeORTContext>().UseSqlite(connection).Options);

        protected override void ConfigureWebHost(IWebHostBuilder builder) => builder.ConfigureServices(services =>
        {
            services.RemoveAll<FarmeORTContext>();
            services.RemoveAll<DbContextOptions<FarmeORTContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<FarmeORTContext>>();
            services.AddDbContext<FarmeORTContext>(options => options.UseSqlite(connection).AddInterceptors(new SaveHook(this), new BeginHook(this)));
        });

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                connection.Dispose();
            }
        }

        private sealed class BeginHook(SqliteApiFactory factory) : DbTransactionInterceptor
        {
            public override InterceptionResult<DbTransaction> TransactionStarting(DbConnection connection,
                TransactionStartingEventData eventData, InterceptionResult<DbTransaction> result)
            {
                var callback = factory.BeforeBegin;
                factory.BeforeBegin = null;
                callback?.Invoke();
                return result;
            }
        }

        private sealed class SaveHook(SqliteApiFactory factory) : SaveChangesInterceptor
        {
            public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
            {
                var callback = factory.BeforeSave;
                factory.BeforeSave = null;
                callback?.Invoke((FarmeORTContext)eventData.Context!);
                return result;
            }
        }
    }
}