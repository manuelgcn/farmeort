using System.Data.Common;

using FarmeORT.Domain;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace FarmeORT.DataAccess.Tests;

[TestClass]
public sealed class PlayerTurnBattleQueryTests
{
    [TestMethod]
    [DataRow(true, 0)]
    [DataRow(false, 0)]
    [DataRow(true, 1)]
    [DataRow(false, 1)]
    [DataRow(true, 6)]
    [DataRow(false, 6)]
    [DataRow(true, 7)]
    [DataRow(false, 7)]
    [DataRow(true, 8)]
    [DataRow(false, 8)]
    public void RelationalQueryMatchesCurrentParticipantWithoutMaterializingHistory(bool firstPlaysFirst, int turns)
    {
        using var database = new RepositoryDatabase();
        using var seed = database.NewContext();
        var organizer = RepositoryDatabase.Organizer();
        var players = Enumerable.Range(0, 4).Select(i => RepositoryDatabase.Player($"TurnPlayer{i}")).ToArray();
        var skills = Enumerable.Range(0, 4).Select(i => RepositoryDatabase.Skill($"TURN0{i}")).ToArray();
        seed.Add(organizer);
        seed.AddRange(players);
        seed.AddRange(skills);
        seed.SaveChanges();
        var tournament = RepositoryDatabase.Tournament(organizer.Id);
        foreach (var player in players)
        {
            tournament.Register(player, []);
        }

        var battle = new Battle(tournament.Registrations[0], tournament.Registrations[1], firstPlaysFirst);
        tournament.Start([battle, new Battle(tournament.Registrations[2], tournament.Registrations[3], true)]);
        for (var turn = 0; turn < turns; turn++)
        {
            battle.Cast(battle.CurrentParticipant.Registration.Player.Id, skills[turn / 2].Id, skills, []);
        }

        new TournamentRepository(seed).Add(tournament);
        var commands = new QueryCommands();
        using var read = new FarmeORTContext(new DbContextOptionsBuilder<FarmeORTContext>()
            .UseSqlite(seed.Database.GetDbConnection()).AddInterceptors(commands).Options);
        var repository = new TournamentRepository(read);
        foreach (var player in players.Take(2))
        {
            commands.Sql.Clear();
            var result = repository.GetTurnBattles(player.Id);
            var hasTurn = battle.Status == BattleStatus.Pending && battle.CurrentParticipant.Registration.Player.Id == player.Id;
            Assert.HasCount(hasTurn ? 1 : 0, result);
            if (hasTurn)
            {
                var entry = result.Single();
                var opponent = players.Take(2).Single(p => p.Id != player.Id);
                Assert.AreEqual(battle.Id, entry.Id);
                Assert.AreEqual(tournament.Id, entry.TournamentId);
                Assert.AreEqual(tournament.Name, entry.TournamentName);
                Assert.AreEqual(1, entry.Round);
                Assert.AreEqual(opponent.Id, entry.OpponentId);
                Assert.AreEqual(opponent.Nickname, entry.OpponentNickname);
            }

            Assert.HasCount(1, commands.Sql);
            StringAssert.Contains(commands.Sql.Single(), "COUNT");
            StringAssert.Contains(commands.Sql.Single(), "ORDER BY");
            Assert.IsEmpty(read.ChangeTracker.Entries());
        }

        Assert.IsEmpty(repository.GetTurnBattles(int.MaxValue));
    }

    private sealed class QueryCommands : DbCommandInterceptor
    {
        public List<string> Sql { get; } = [];

        public override InterceptionResult<DbDataReader> ReaderExecuting(DbCommand command,
            CommandEventData eventData, InterceptionResult<DbDataReader> result)
        {
            Sql.Add(command.CommandText);
            return result;
        }
    }
}
