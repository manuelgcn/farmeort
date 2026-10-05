using FarmeORT.Domain;

namespace FarmeORT.IBusinessLogic;

public interface IBattleFactory
{
    Battle Create(Registration first, Registration second);
}
