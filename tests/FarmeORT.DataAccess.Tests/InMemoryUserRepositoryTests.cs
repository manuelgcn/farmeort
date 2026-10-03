using FarmeORT.Domain;
using FarmeORT.IDataAccess;

namespace FarmeORT.DataAccess.Tests;

[TestClass]
public sealed class InMemoryUserRepositoryTests
{
    [TestMethod]
    public void GetByEmail_IgnoresCaseAndPreservesExactUser()
    {
        IUserRepository repository = new InMemoryUserRepository();
        var user = CreateValidUser("Juan@example.com", "Chopa");
        repository.Add(user);

        Assert.AreSame(user, repository.GetByEmail("juan@EXAMPLE.com"));
        Assert.AreEqual("Juan@example.com", user.Email);
    }

    [TestMethod]
    public void GetByEmail_WithUnknownEmailReturnsNull()
    {
        IUserRepository repository = new InMemoryUserRepository();
        repository.Add(CreateValidUser());

        Assert.IsNull(repository.GetByEmail("unknown@example.com"));
    }

    [TestMethod]
    public void ExistsByEmail_IgnoresCaseAndPreservesStoredValue()
    {
        var repository = new InMemoryUserRepository();
        var user = CreateValidUser("Juan@example.com", "Chopa");
        repository.Add(user);

        Assert.IsTrue(repository.ExistsByEmail("juan@example.com"));
        Assert.AreEqual("Juan@example.com", user.Email);
    }

    [TestMethod]
    public void ExistsByNickname_IgnoresCaseAndPreservesStoredValue()
    {
        var repository = new InMemoryUserRepository();
        var user = CreateValidUser("Juan@example.com", "Chopa");
        repository.Add(user);

        Assert.IsTrue(repository.ExistsByNickname("chopa"));
        Assert.AreEqual("Chopa", user.Nickname);
    }

    [TestMethod]
    public void Add_AssignsGeneratedNonZeroId()
    {
        IUserRepository repository = new InMemoryUserRepository();
        var user = CreateValidUser();
        Assert.AreEqual(0, user.Id);

        repository.Add(user);

        Assert.IsGreaterThan(0, user.Id);
    }

    [TestMethod]
    public void Add_MultipleUsers_AssignsDifferentIds()
    {
        IUserRepository repository = new InMemoryUserRepository();
        var firstUser = CreateValidUser();
        var secondUser = CreateValidUser("ana@example.com", "Ana123");

        repository.Add(firstUser);
        repository.Add(secondUser);

        Assert.AreNotEqual(firstUser.Id, secondUser.Id);
    }

    [TestMethod]
    public void ExistsByEmail_WithExistingEmail_ReturnsTrue()
    {
        IUserRepository repository = new InMemoryUserRepository();
        repository.Add(CreateValidUser());

        var exists = repository.ExistsByEmail("juan@example.com");

        Assert.IsTrue(exists);
    }

    [TestMethod]
    public void ExistsByEmail_WithUnknownEmail_ReturnsFalse()
    {
        IUserRepository repository = new InMemoryUserRepository();
        repository.Add(CreateValidUser());

        var exists = repository.ExistsByEmail("unknown@example.com");

        Assert.IsFalse(exists);
    }

    [TestMethod]
    public void ExistsByNickname_WithExistingNickname_ReturnsTrue()
    {
        IUserRepository repository = new InMemoryUserRepository();
        repository.Add(CreateValidUser());

        var exists = repository.ExistsByNickname("Chopa123");

        Assert.IsTrue(exists);
    }

    [TestMethod]
    public void ExistsByNickname_WithUnknownNickname_ReturnsFalse()
    {
        IUserRepository repository = new InMemoryUserRepository();
        repository.Add(CreateValidUser());

        var exists = repository.ExistsByNickname("Unknown123");

        Assert.IsFalse(exists);
    }

    [TestMethod]
    public void GetByIdReturnsAddedUser()
    {
        IUserRepository repository = new InMemoryUserRepository();
        var user = CreateValidUser();
        repository.Add(user);

        Assert.AreSame(user, repository.GetById(user.Id));
    }

    private static User CreateValidUser(
        string email = "juan@example.com",
        string nickname = "Chopa123")
    {
        return new User(
            name: "Juan",
            lastName: "Ciapessoni",
            email: email,
            nickname: nickname,
            password: "ValidPassword#123",
            birthDate: new DateTime(2000, 1, 1),
            role: Role.Player);
    }
}