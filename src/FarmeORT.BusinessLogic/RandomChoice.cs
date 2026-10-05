using FarmeORT.IBusinessLogic;

namespace FarmeORT.BusinessLogic;

public sealed class RandomChoice : IRandomChoice
{
    public bool ChooseFirst() => Random.Shared.Next(2) == 0;
}
