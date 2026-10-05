using FarmeORT.Domain;

namespace FarmeORT.IBusinessLogic;

public interface IPairingStrategy
{
    IReadOnlyList<(Registration First, Registration Second)> Pair(IEnumerable<Registration> registrations);
}
