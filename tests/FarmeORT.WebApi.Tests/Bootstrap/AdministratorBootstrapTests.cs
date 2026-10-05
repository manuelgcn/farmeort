using FarmeORT.DataAccess;
using FarmeORT.WebApi.Bootstrap;

namespace FarmeORT.WebApi.Tests.Bootstrap;

[TestClass]
public sealed class AdministratorBootstrapTests
{
    [TestMethod]
    public void SeedTwiceDoesNotDuplicateSeededUsers()
    {
        var users = new InMemoryUserRepository();
        AdministratorBootstrap.Seed(users);

        AdministratorBootstrap.Seed(users);

        Assert.HasCount(2, users.GetAll(user => true).ToArray());
    }
}