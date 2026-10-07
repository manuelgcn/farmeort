using FarmeORT.Domain;
using FarmeORT.IDataAccess;

namespace FarmeORT.DataAccess.Tests;

[TestClass]
public sealed class InMemoryUserRepositoryTests
{
    [TestMethod]
    public void GetById_ReturnsStoredReferenceOrNull()
    {
        IUserRepository repository = new InMemoryUserRepository();
        var user = CreateValidUser();
        repository.Add(user);
        Assert.AreSame(user, repository.GetById(user.Id));
        Assert.IsNull(repository.GetById(user.Id + 1));
    }

    [TestMethod]
    public void GetAll_AppliesPredicate()
    {
        IUserRepository repository = new InMemoryUserRepository();
        var user = CreateValidUser();
        repository.Add(user);
        repository.Add(CreateValidUser("ana@example.com", "Ana123"));
        CollectionAssert.AreEqual(new[] { user }, repository.GetAll(u => u.Email == user.Email).ToArray());
        Assert.HasCount(2, repository.GetAll(u => true).ToArray());
        Assert.HasCount(0, repository.GetAll(u => false).ToArray());
    }

    [TestMethod]
    public void Uniqueness_ExcludesOnlyCurrentUserAndIgnoresCase()
    {
        IUserRepository repository = new InMemoryUserRepository();
        var user = CreateValidUser();
        var other = CreateValidUser("ana@example.com", "Ana123");
        repository.Add(user);
        repository.Add(other);
        Assert.IsFalse(repository.ExistsByEmail(user.Email.ToUpperInvariant(), user.Id));
        Assert.IsFalse(repository.ExistsByNickname(user.Nickname.ToUpperInvariant(), user.Id));
        Assert.IsTrue(repository.ExistsByEmail(other.Email.ToUpperInvariant(), user.Id));
        Assert.IsTrue(repository.ExistsByNickname(other.Nickname.ToUpperInvariant(), user.Id));
    }

    [TestMethod]
    public void Update_PreservesSharedReference()
    {
        IUserRepository repository = new InMemoryUserRepository();
        var user = CreateValidUser();
        repository.Add(user);
        user.Name = "Updated";
        repository.Update(user);
        Assert.AreSame(user, repository.GetById(user.Id));
        Assert.AreEqual("Updated", repository.GetById(user.Id)!.Name);
    }

    [TestMethod]
    public void Remove_RemovesOnlyTargetAndIdsRemainMonotonic()
    {
        IUserRepository repository = new InMemoryUserRepository();
        var first = CreateValidUser();
        var last = CreateValidUser("ana@example.com", "Ana123");
        repository.Add(first);
        repository.Add(last);
        var lastId = last.Id;
        repository.Remove(last);
        repository.Remove(last);
        Assert.IsNull(repository.GetById(lastId));
        Assert.AreSame(first, repository.GetById(first.Id));
        var next = CreateValidUser("next@example.com", "Next123");
        repository.Add(next);
        Assert.IsGreaterThan(lastId, next.Id);
        Assert.HasCount(2, repository.GetAll(u => true).ToArray());
    }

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

    [TestMethod]
    public void RemoveHidesUserButPreservesIdentityAndUniqueness()
    {
        var repository = new InMemoryUserRepository();
        var user = CreateValidUser();
        repository.Add(user);
        var registration = new Registration(user);
        Assert.IsFalse(user.IsDeleted);

        repository.Remove(user);

        Assert.IsTrue(user.IsDeleted);
        Assert.AreSame(user, registration.Player);
        Assert.IsNull(repository.GetById(user.Id));
        Assert.AreSame(user, repository.GetByIdIncludingDeleted(user.Id));
        Assert.IsNull(repository.GetByEmail(user.Email));
        Assert.HasCount(0, repository.GetAll(u => true).ToArray());
        Assert.IsTrue(repository.ExistsByEmail(user.Email.ToUpperInvariant()));
        Assert.IsTrue(repository.ExistsByNickname(user.Nickname.ToUpperInvariant()));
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
            passwordHash: "ValidPassword#123",
            birthDate: new DateTime(2000, 1, 1),
            role: Role.Player);
    }
}