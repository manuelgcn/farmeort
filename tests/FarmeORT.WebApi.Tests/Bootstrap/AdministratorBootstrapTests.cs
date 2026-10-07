using FarmeORT.BusinessLogic;
using FarmeORT.IDataAccess;
using Microsoft.Extensions.DependencyInjection;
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

    [TestMethod]
    public void BootstrapStoresHashesVerifyingTheDocumentedCredentials()
    {
        using var factory = new InMemoryApiFactory();
        using var client = factory.CreateClient();
        var users = factory.Services.GetRequiredService<IUserRepository>();
        var hasher = new IdentityPasswordHasher();
        var admin = users.GetByEmail("admin@farmeort.local")!;
        var organizer = users.GetByEmail("organizador@farmeort.local")!;

        Assert.IsTrue(hasher.Verify("AdminPassword#123", admin.PasswordHash));
        Assert.IsTrue(hasher.Verify("OrganizerPassword#123", organizer.PasswordHash));
    }
}
