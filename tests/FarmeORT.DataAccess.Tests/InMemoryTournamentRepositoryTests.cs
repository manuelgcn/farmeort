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
        var first = aura.Register(Player(1), []);
        repository.Update(aura);
        var second = mewing.Register(Player(2), []);
        repository.Update(mewing);
        repository.Update(aura);

        Assert.AreEqual(1, first.Id);
        Assert.AreEqual(2, second.Id);
    }

    private static User Player(int id) =>
        new("Pedro", "Perez", $"player{id}@farmeort.uy", $"player{id}", "PepePassword#12345", new DateTime(2000, 1, 1), Role.Player)
        {
            Id = id,
        };

    private static Tournament TournamentWithCode(string code) => new() { Code = code };
}