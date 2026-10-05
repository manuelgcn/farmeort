using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;

namespace FarmeORT.BusinessLogic;

public sealed class EloPairingStrategy : IPairingStrategy
{
    public IReadOnlyList<(Registration First, Registration Second)> Pair(IEnumerable<Registration> registrations)
    {
        var ordered = registrations
            .OrderByDescending(registration => registration.Player.Elo)
            .ThenBy(registration => registration.Player.Id)
            .ToList();
        var pairs = new List<(Registration First, Registration Second)>();

        for (var index = 0; index < ordered.Count / 2; index++)
        {
            pairs.Add((ordered[index], ordered[ordered.Count - 1 - index]));
        }

        return pairs.AsReadOnly();
    }
}
