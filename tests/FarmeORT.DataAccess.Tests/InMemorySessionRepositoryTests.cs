using FarmeORT.Domain;
using FarmeORT.IDataAccess;

namespace FarmeORT.DataAccess.Tests;

[TestClass]
public sealed class InMemorySessionRepositoryTests
{
    [TestMethod]
    public void Add_GetByTokenReturnsExactSession()
    {
        ISessionRepository repository = new InMemorySessionRepository();
        var session = CreateSession("AbC123");

        repository.Add(session);

        Assert.AreSame(session, repository.GetByToken("AbC123"));
    }

    [TestMethod]
    [DataRow("unknown")]
    [DataRow("abc123")]
    [DataRow(" AbC123 ")]
    public void GetByToken_WithoutExactMatchReturnsNull(string token)
    {
        var repository = new InMemorySessionRepository();
        repository.Add(CreateSession("AbC123"));

        Assert.IsNull(repository.GetByToken(token));
    }

    [TestMethod]
    public void Remove_RemovesOnlyRequestedSession()
    {
        var repository = new InMemorySessionRepository();
        var removed = CreateSession("first");
        var remaining = new Session("second", removed.User);
        repository.Add(removed);
        repository.Add(remaining);

        repository.Remove(removed);

        Assert.IsNull(repository.GetByToken("first"));
        Assert.AreSame(remaining, repository.GetByToken("second"));
    }

    private static Session CreateSession(string token) => new(token,
        new User("Juan", "Perez", "Juan@example.com", "Juan123", "ValidPassword#123",
            new DateTime(2000, 1, 1), Role.Player));
}
