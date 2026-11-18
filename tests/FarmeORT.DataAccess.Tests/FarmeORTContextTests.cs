using FarmeORT.Domain;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FarmeORT.DataAccess.Tests;

[TestClass]
public sealed class FarmeORTContextTests
{
    private readonly SqliteConnection connection = new("DataSource=:memory:");

    [TestInitialize]
    public void OpenDatabase()
    {
        connection.Open();
        using var context = NewContext();
        context.Database.EnsureCreated();
    }

    [TestCleanup]
    public void CloseDatabase() => connection.Dispose();

    [TestMethod]
    public void SavedTournamentIsReadBackWithItsRegistrationsAndRequiredSkills()
    {
        int tournamentId;
        using (var context = NewContext())
        {
            var organizer = Organizer();
            var player = Player();
            var skill = AuraFarmingSkill();
            context.AddRange(organizer, player, skill);
            context.SaveChanges();

            var tournament = AuraTournament(organizer.Id);
            tournament.RequiredSkillIds = [skill.Id];
            tournament.Registrations.Add(new Registration(player));
            context.Add(tournament);
            context.SaveChanges();
            tournamentId = tournament.Id;
        }

        using var readContext = NewContext();
        var savedTournament = readContext.Tournaments
            .Include(t => t.Registrations)
            .ThenInclude(r => r.Player)
            .Single(t => t.Id == tournamentId);

        Assert.AreEqual("AURA2026", savedTournament.Code);
        Assert.HasCount(1, savedTournament.RequiredSkillIds);
        Assert.AreEqual("jugador1", savedTournament.Registrations.Single().Player.Nickname);
    }

    [TestMethod]
    public void SoftDeletedUserAndHistoricalRegistrationArePersisted()
    {
        using (var context = NewContext())
        {
            var organizer = Organizer();
            var player = Player();
            context.AddRange(organizer, player);
            context.SaveChanges();
            var tournament = AuraTournament(organizer.Id);
            tournament.Status = TournamentStatus.Finished;
            tournament.Registrations.Add(new Registration(player));
            context.Add(tournament);
            player.MarkDeleted();
            context.SaveChanges();
        }

        using var readContext = NewContext();
        var registration = readContext.Registrations.Include(r => r.Player).Single();
        Assert.IsTrue(registration.Player.IsDeleted);
        Assert.AreEqual("jugador1", registration.Player.Nickname);
        Assert.AreEqual(2, readContext.Users.Count());
    }

    private FarmeORTContext NewContext() =>
        new(new DbContextOptionsBuilder<FarmeORTContext>().UseSqlite(connection).Options);

    private static User Organizer() =>
        new("Ana", "Organiza", "ana@farmeort.com", "organiza1", "OrganizerPassword#1", new DateTime(1990, 1, 1), Role.Organizer);

    private static User Player() =>
        new("Juan", "Jugador", "juan@farmeort.com", "jugador1", "PlayerPassword#123", new DateTime(2000, 1, 1), Role.Player);

    private static Skill AuraFarmingSkill() => new()
    {
        Code = "AURA01",
        Name = "Aura farming",
        Description = "Posar con confianza hasta que el aura sube.",
        Category = SkillCategory.Gestual,
        Difficulty = 3,
    };

    private static Tournament AuraTournament(int organizerId)
    {
        var tournament = new Tournament
        {
            Code = "AURA2026",
            Name = "Copa del Aura",
            Description = "Torneo de batallas de aura de prueba.",
            Capacity = 8,
            OrganizerId = organizerId,
            EloRuleId = 1,
        };
        tournament.SetDates(DateOnly.FromDateTime(DateTime.Today), DateOnly.FromDateTime(DateTime.Today.AddDays(7)));
        return tournament;
    }
}