using System.Reflection;

using FarmeORT.Domain;
using FarmeORT.Exceptions;

using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace FarmeORT.DataAccess.Tests;

[TestClass]
public sealed class PersistenceConflictTranslationTests
{
    [TestMethod]
    [DataRow(2601, "dbo.Registrations", "IX_Registrations_TournamentId_PlayerId", true, false)]
    [DataRow(2627, "dbo.Registrations", "IX_Registrations_TournamentId_PlayerId", true, true)]
    [DataRow(2601, "dbo.Users", "IX_Registrations_TournamentId_PlayerId", false, false)]
    [DataRow(2601, "dbo.Registrations", "IX_Registrations_TournamentId_PlayerId_Other", false, false)]
    [DataRow(2627, "dbo.Registrations", "PK_Registrations", false, true)]
    [DataRow(547, "dbo.Registrations", "IX_Registrations_TournamentId_PlayerId", false, false)]
    [DataRow(-2, "dbo.Registrations", "IX_Registrations_TournamentId_PlayerId", false, true)]
    public async Task SqlServerRequiresUniqueCodeExactTableAndExactIndex(int number, string table, string index, bool duplicate, bool asynchronous)
    {
        using var database = new RepositoryDatabase();
        using var context = database.NewContext();
        // SqlClient construido para clasificar; no representa una conexión SQL Server real.
        var failure = new DbUpdateException("Detalle interno", SqlFailure(number, $"Duplicate in object '{table}', index '{index}'."));
        context.SavingChanges += (_, _) => throw failure;
        if (duplicate)
        {
            if (asynchronous)
            {
                await Assert.ThrowsExactlyAsync<PlayerAlreadyRegisteredException>(() => context.SaveChangesAsync());
            }
            else
            {
                Assert.ThrowsExactly<PlayerAlreadyRegisteredException>(() => context.SaveChanges());
            }
        }
        else if (asynchronous)
        {
            Assert.AreSame(failure, await Assert.ThrowsExactlyAsync<DbUpdateException>(() => context.SaveChangesAsync()));
        }
        else
        {
            Assert.AreSame(failure, Assert.ThrowsExactly<DbUpdateException>(() => context.SaveChanges()));
        }
    }

    [TestMethod]
    [DataRow(19, 2067, "Users.Nickname")]
    [DataRow(19, 2067, "Registrations.TournamentId, Registrations.PlayerId, Registrations.Status")]
    [DataRow(19, 787, "Registrations.TournamentId, Registrations.PlayerId")]
    [DataRow(5, 2067, "Registrations.TournamentId, Registrations.PlayerId")]
    public void SqliteRejectsOtherColumnsAndOtherConstraintCodes(int code, int extendedCode, string columns)
    {
        using var database = new RepositoryDatabase();
        using var context = database.NewContext();
        var failure = new DbUpdateException("Detalle interno", new SqliteException($"SQLite Error {code}: 'UNIQUE constraint failed: {columns}'.", code, extendedCode));
        context.SavingChanges += (_, _) => throw failure;
        Assert.AreSame(failure, Assert.ThrowsExactly<DbUpdateException>(() => context.SaveChanges()));
    }

    [TestMethod]
    public async Task RealAsyncAcceptedDuplicateIsTranslatedAfterRollingBackTheWholeSave()
    {
        using var database = new RepositoryDatabase();
        using (var seed = database.NewContext())
        {
            var organizer = RepositoryDatabase.Organizer();
            var player = RepositoryDatabase.Player();
            seed.AddRange(organizer, player);
            await seed.SaveChangesAsync();
            var tournament = RepositoryDatabase.Tournament(organizer.Id);
            tournament.Register(player, []);
            new TournamentRepository(seed).Add(tournament);
        }

        using var write = database.NewContext();
        var saved = new TournamentRepository(write).GetById(1)!;
        saved.Name = "Nombre que debe revertirse";
        saved.Registrations.Add(new Registration(saved.Registrations.Single().Player));
        await Assert.ThrowsExactlyAsync<PlayerAlreadyRegisteredException>(() => write.SaveChangesAsync());
        using var read = database.NewContext();
        var original = new TournamentRepository(read).GetById(1)!;
        Assert.AreEqual("Copa del Aura", original.Name);
        Assert.HasCount(1, original.Registrations);
    }

    // Directo al contexto: lo que se verifica es que su traducción no confunda otra unicidad con una inscripción.
    [TestMethod]
    public void RealUserUniqueConstraintRemainsAnUntranslatedDatabaseFailure()
    {
        using var database = new RepositoryDatabase();
        using (var seed = database.NewContext())
        {
            new UserRepository(seed).Add(RepositoryDatabase.Player());
        }

        using var write = database.NewContext();
        var duplicate = RepositoryDatabase.Player();
        duplicate.Email = "different@example.com";
        write.Users.Add(duplicate);
        var failure = Assert.ThrowsExactly<DbUpdateException>(() => write.SaveChanges());
        Assert.AreEqual(2067, ((SqliteException)failure.InnerException!).SqliteExtendedErrorCode);
        using var read = database.NewContext();
        Assert.AreEqual(1, read.Users.Count());
    }

    [TestMethod]
    public async Task UnknownDatabaseFailureIsNotTranslated()
    {
        using var database = new RepositoryDatabase();
        using var context = database.NewContext();
        var failure = new DbUpdateException("Detalle interno", new InvalidOperationException("Conexión interrumpida"));
        context.SavingChanges += (_, _) => throw failure;
        Assert.AreSame(failure, await Assert.ThrowsExactlyAsync<DbUpdateException>(() => context.SaveChangesAsync()));
    }

    private static SqlException SqlFailure(int number, string message)
    {
        var flags = BindingFlags.NonPublic | BindingFlags.Instance;
        var constructor = typeof(SqlError).GetConstructors(flags).Single(c => c.GetParameters().Length == 9
            && c.GetParameters()[8].ParameterType == typeof(Exception));
        var error = (SqlError)constructor.Invoke([number, (byte)1, (byte)14, "TestServer", message, "TestProcedure", 1, 0, null]);
        var errors = (SqlErrorCollection)Activator.CreateInstance(typeof(SqlErrorCollection), nonPublic: true)!;
        typeof(SqlErrorCollection).GetMethod("Add", flags)!.Invoke(errors, [error]);
        return (SqlException)typeof(SqlException).GetMethod("CreateException", BindingFlags.NonPublic | BindingFlags.Static,
            null, [typeof(SqlErrorCollection), typeof(string)], null)!.Invoke(null, [errors, "16.0"])!;
    }
}