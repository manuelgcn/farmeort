using FarmeORT.BusinessLogic;
using FarmeORT.DataAccess;
using FarmeORT.IDataAccess;
using FarmeORT.WebApi.Bootstrap;

using Microsoft.Extensions.DependencyInjection;

using Moq;

namespace FarmeORT.WebApi.Tests.Bootstrap;

[TestClass]
public sealed class AdministratorBootstrapTests
{
    [TestMethod]
    public void SeedTwiceDoesNotDuplicateSeededUsers()
    {
        var users = new InMemoryUserRepository();
        var service = new UserService(users, Mock.Of<IBattleRepository>(), Mock.Of<ITournamentRepository>(),
            Mock.Of<ISessionRepository>(), new IdentityPasswordHasher());
        AdministratorBootstrap.Seed(users, service);

        AdministratorBootstrap.Seed(users, service);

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

    [TestMethod]
    public void SeedPreservesExistingAndDeletedIdentitiesWithoutCallingCreation()
    {
        var users = new InMemoryUserRepository();
        var creator = new UserService(users, Mock.Of<IBattleRepository>(), Mock.Of<ITournamentRepository>(),
            Mock.Of<ISessionRepository>(), new IdentityPasswordHasher());
        AdministratorBootstrap.Seed(users, creator);
        var admin = users.GetByEmail("admin@farmeort.local")!;
        var organizer = users.GetByEmail("organizador@farmeort.local")!;
        var adminHash = admin.PasswordHash;
        var organizerHash = organizer.PasswordHash;
        users.Remove(admin);
        var unused = new Mock<FarmeORT.IBusinessLogic.IUserService>(MockBehavior.Strict);

        AdministratorBootstrap.Seed(users, unused.Object);

        unused.VerifyNoOtherCalls();
        Assert.IsTrue(admin.IsDeleted);
        Assert.IsNull(users.GetByEmail(admin.Email));
        Assert.AreSame(organizer, users.GetByEmail(organizer.Email));
        Assert.AreEqual(adminHash, admin.PasswordHash);
        Assert.AreEqual(organizerHash, organizer.PasswordHash);
    }

}