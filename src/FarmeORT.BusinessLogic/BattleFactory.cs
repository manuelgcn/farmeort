using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;

namespace FarmeORT.BusinessLogic;

public sealed class BattleFactory(IRandomChoice randomChoice) : IBattleFactory
{
    public Battle Create(Registration first, Registration second) =>
        new(first, second, first.Player.Elo == second.Player.Elo
            ? randomChoice.ChooseFirst()
            : first.Player.Elo > second.Player.Elo);
}
