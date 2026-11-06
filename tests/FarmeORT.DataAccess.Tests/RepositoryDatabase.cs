using FarmeORT.Domain;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FarmeORT.DataAccess.Tests;

internal sealed class RepositoryDatabase : IDisposable
{
    public const string TestPasswordHash = "AQAAAAIAAYagAAAAEAsIbSAa99ytI1j89J2N6h8WJd4VUaySfjWgnBcqEl0AgEluxwwxcZKRGQfnAEDD0Q==";

    private readonly SqliteConnection connection = new("DataSource=:memory:");

    public RepositoryDatabase()
    {
        connection.Open();
        using var context = NewContext();
        context.Database.EnsureCreated();
    }

    public FarmeORTContext NewContext() =>
        new(new DbContextOptionsBuilder<FarmeORTContext>().UseSqlite(connection).Options);

    public void Dispose() => connection.Dispose();

    public static User Player(string nickname = "PlayerOne") =>
        new("Juan", "Ciapessoni", $"{nickname}@example.com", nickname, TestPasswordHash, new DateTime(2000, 1, 1), Role.Player);

    public static Skill Skill(string code = "AURA01") => new()
    {
        Code = code,
        Name = "Aura farming",
        Description = "Posar con confianza hasta que el aura sube.",
        Category = SkillCategory.Gestual,
        Difficulty = 3,
    };

    public static User Organizer() =>
        new("Ana", "Organiza", "ana@example.com", "Organizer", TestPasswordHash, new DateTime(1990, 1, 1), Role.Organizer);

    public static Tournament Tournament(int organizerId, string code = "AURA2026")
    {
        var tournament = new Tournament
        {
            Code = code,
            Name = "Copa del Aura",
            Description = "Torneo de batallas de aura de prueba.",
            Capacity = 4,
            OrganizerId = organizerId,
            EloRuleId = 1,
        };
        tournament.SetDates(DateOnly.FromDateTime(DateTime.Today), DateOnly.FromDateTime(DateTime.Today.AddDays(7)));
        return tournament;
    }
}