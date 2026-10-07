using FarmeORT.Domain;

namespace FarmeORT.DataAccess.Tests;

[TestClass]
public sealed class InMemoryTournamentRepositoryTests
{
    private readonly InMemoryTournamentRepository repository = new();

    [TestMethod]
    public void GetAllForEmptyRepositoryReturnsEmptyCollection()
    {
        Assert.IsEmpty(repository.GetAll());
    }

    [TestMethod]
    public void GetAllReturnsMaterializedCollectionWithStoredReferences()
    {
        var first = repository.Add(TournamentWithCode("AURA2026"));
        var second = repository.Add(TournamentWithCode("MEWING2026"));

        var result = repository.GetAll();
        repository.Add(TournamentWithCode("OTHER2026"));

        var items = result.ToList();
        Assert.HasCount(2, items);
        Assert.AreSame(first, items[0]);
        Assert.AreSame(second, items[1]);
    }

    [TestMethod]
    public void GetAllWithPredicateReturnsOnlyMatchingTournaments()
    {
        repository.Add(TournamentWithCode("AURA2026"));
        var mewing = repository.Add(TournamentWithCode("MEWING2026"));

        var result = repository.GetAll(tournament => tournament.Code.StartsWith("MEW"));

        Assert.AreSame(mewing, result.Single());
    }

    [TestMethod]
    public void AddAssignsConsecutiveIds()
    {
        var firstTournament = repository.Add(TournamentWithCode("AURA2026"));
        var secondTournament = repository.Add(TournamentWithCode("MEWING2026"));

        Assert.AreEqual(1, firstTournament.Id);
        Assert.AreEqual(2, secondTournament.Id);
    }

    [TestMethod]
    public void GetByIdReturnsAddedTournament()
    {
        var addedTournament = repository.Add(TournamentWithCode("AURA2026"));

        Assert.AreSame(addedTournament, repository.GetById(addedTournament.Id));
    }

    [TestMethod]
    public void ExistsByCodeIgnoresCase()
    {
        repository.Add(TournamentWithCode("AURA2026"));

        Assert.IsTrue(repository.ExistsByCode("aura2026"));
    }

    [TestMethod]
    public void ExistsByCodeExcludesGivenTournament()
    {
        var tournament = repository.Add(TournamentWithCode("AURA2026"));

        Assert.IsFalse(repository.ExistsByCode("AURA2026", excludeTournamentId: tournament.Id));
    }

    [TestMethod]
    public void UpdateKeepsModifiedTournament()
    {
        var tournament = repository.Add(TournamentWithCode("AURA2026"));
        tournament.Code = "MEWING2026";

        repository.Update(tournament);

        Assert.AreEqual("MEWING2026", repository.GetById(tournament.Id)!.Code);
    }

    [TestMethod]
    public void UpdateAssignsConsecutiveIdsToNewRegistrationsAcrossTournaments()
    {
        var aura = repository.Add(new Tournament { Code = "AURA2026", Capacity = 4 });
        var mewing = repository.Add(new Tournament { Code = "MEWING2026", Capacity = 4 });
        var first = aura.Register(Player(1), [], DateOnly.FromDateTime(DateTime.Today));
        repository.Update(aura);
        var second = mewing.Register(Player(2), [], DateOnly.FromDateTime(DateTime.Today));
        repository.Update(mewing);
        repository.Update(aura);

        Assert.AreEqual(1, first.Id);
        Assert.AreEqual(2, second.Id);
    }

    [TestMethod]
    public void UpdateAssignsStableUniqueRoundAndBattleIdsAcrossTournaments()
    {
        var first = repository.Add(new Tournament { Capacity = 4 });
        var second = repository.Add(new Tournament { Capacity = 4 });
        var rounds = new List<Round>();
        foreach (var tournament in new[] { first, second, first })
        {
            if (tournament.Registrations.Count == 0)
            {
                tournament.Register(Player(1), [], DateOnly.FromDateTime(DateTime.Today));
                tournament.Register(Player(2), [], DateOnly.FromDateTime(DateTime.Today));
            }
            var round = tournament.AddRound([new Battle(tournament.Registrations[0], tournament.Registrations[1], true)]);
            repository.Update(tournament);
            rounds.Add(round);
        }
        var roundIds = rounds.Select(r => r.Id).ToArray();
        var battleIds = rounds.SelectMany(r => r.Battles).Select(b => b.Id).ToArray();
        repository.Update(first);
        repository.Update(second);

        Assert.IsTrue(roundIds.All(id => id > 0));
        Assert.IsTrue(battleIds.All(id => id > 0));
        Assert.AreEqual(3, roundIds.Distinct().Count());
        Assert.AreEqual(3, battleIds.Distinct().Count());
        CollectionAssert.AreEqual(roundIds, rounds.Select(r => r.Id).ToArray());
        CollectionAssert.AreEqual(battleIds, rounds.SelectMany(r => r.Battles).Select(b => b.Id).ToArray());
    }

    [TestMethod]
    public void AddPreservesExistingIdsAndAssignsNewIdsWithoutCollisions()
    {
        var tournament = new Tournament { Capacity = 4 };
        var first = tournament.Register(Player(1), [], DateOnly.FromDateTime(DateTime.Today));
        var second = tournament.Register(Player(2), [], DateOnly.FromDateTime(DateTime.Today));
        var existing = tournament.AddRound([new Battle(first, second, true) { Id = 1 }]);
        existing.Id = 1;
        var added = tournament.AddRound([new Battle(first, second, true)]);

        repository.Add(tournament);

        Assert.AreEqual(1, existing.Id);
        Assert.AreEqual(1, existing.Battles.Single().Id);
        Assert.IsGreaterThan(1, added.Id);
        Assert.IsGreaterThan(1, added.Battles.Single().Id);
        repository.Update(tournament);
        Assert.AreEqual(1, existing.Id);
        Assert.AreEqual(1, existing.Battles.Single().Id);
    }

    [TestMethod]
    public void GetByBattleIdReturnsTheTournamentThatContainsTheBattle()
    {
        repository.Add(TournamentWithCode("AURA2026"));
        var tournament = new Tournament { Capacity = 4 };
        var battle = new Battle(tournament.Register(Player(1), [], DateOnly.FromDateTime(DateTime.Today)), tournament.Register(Player(2), [], DateOnly.FromDateTime(DateTime.Today)), true);
        tournament.AddRound([battle]);
        repository.Add(tournament);

        Assert.AreSame(tournament, repository.GetByBattleId(battle.Id));
        Assert.IsNull(repository.GetByBattleId(battle.Id + 1));
    }

    private static User Player(int id) =>
        new("Pedro", "Perez", $"player{id}@farmeort.uy", $"player{id}", "PepePassword#12345", new DateTime(2000, 1, 1), Role.Player)
        {
            Id = id,
        };

    private static Tournament TournamentWithCode(string code) => new() { Code = code };
}