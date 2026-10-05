using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;

namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class EloPairingStrategyTests
{
    [TestMethod]
    public void FourPlayersArePairedByCurrentEloFromExtremes()
    {
        var first = RegistrationFor(1, 1400);
        var second = RegistrationFor(2, 1300);
        var third = RegistrationFor(3, 1200);
        var fourth = RegistrationFor(4, 1100);
        fourth.Player.Elo = 1500;
        Registration[] registrations = [third, first, fourth, second];
        IPairingStrategy strategy = new EloPairingStrategy();

        var pairs = strategy.Pair(registrations);

        CollectionAssert.AreEqual(
            new[] { (fourth, third), (first, second) }, pairs.ToArray());
        CollectionAssert.AreEqual(new[] { third, first, fourth, second }, registrations);
    }

    private static Registration RegistrationFor(int playerId, int elo) =>
        new(new User("Pedro", "Perez", $"player{playerId}@farmeort.uy", $"player{playerId}",
            "PepePassword#12345", new DateTime(2000, 1, 1), Role.Player) { Id = playerId, Elo = elo });
}
