using FarmeORT.IDataAccess;

namespace FarmeORT.DataAccess.Tests;

[TestClass]
public sealed class InMemoryBattleRepositoryTests
{
    [TestMethod]
    public void UnknownUserHasNoUnresolvedBattles()
    {
        IBattleRepository repository = new InMemoryBattleRepository();
        Assert.IsFalse(repository.HasUnresolvedBattles(7));
    }

    [TestMethod]
    public void MarkingUserOnlyMarksThatUserAndIsIdempotent()
    {
        var repository = new InMemoryBattleRepository();
        repository.MarkUserWithUnresolvedBattle(7);
        repository.MarkUserWithUnresolvedBattle(7);

        Assert.IsTrue(repository.HasUnresolvedBattles(7));
        Assert.IsFalse(repository.HasUnresolvedBattles(8));
        Assert.IsFalse(new InMemoryBattleRepository().HasUnresolvedBattles(7));
    }
}
