using FarmeORT.Domain;

using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FarmeORT.DataAccess.Tests;

internal sealed class RepositoryDatabase : IDisposable
{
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
        new("Juan", "Ciapessoni", $"{nickname}@example.com", nickname, "ValidPassword#123", new DateTime(2000, 1, 1), Role.Player);

    public static Skill Skill(string code = "AURA01") => new()
    {
        Code = code,
        Name = "Aura farming",
        Description = "Posar con confianza hasta que el aura sube.",
        Category = SkillCategory.Gestual,
        Difficulty = 3,
    };
}
