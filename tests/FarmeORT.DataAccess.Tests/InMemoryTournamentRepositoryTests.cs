using FarmeORT.Domain;

namespace FarmeORT.DataAccess.Tests;

[TestClass]
public sealed class InMemoryTournamentRepositoryTests
{
    private readonly InMemoryTournamentRepository repository = new();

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

    private static Tournament TournamentWithCode(string code) => new() { Code = code };
}