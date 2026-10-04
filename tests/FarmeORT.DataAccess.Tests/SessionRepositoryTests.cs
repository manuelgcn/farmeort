using FarmeORT.Domain;

namespace FarmeORT.DataAccess.Tests;

[TestClass]
public sealed class SessionRepositoryTests
{
    [TestMethod]
    public void AddPersistsMultipleSessionsAndLoadsDetachedUserWithoutDuplicatingIt()
    {
        using var database = new RepositoryDatabase();
        var user = RepositoryDatabase.Player();
        using (var context = database.NewContext())
        {
            new UserRepository(context).Add(user);
        }

        using (var context = database.NewContext())
        {
            var repository = new SessionRepository(context);
            repository.Add(new Session("FirstToken", user));
            repository.Add(new Session("SecondToken", user));
        }

        using var read = database.NewContext();
        var queries = new SessionRepository(read);
        var saved = queries.GetByToken("FirstToken")!;
        Assert.AreEqual("FirstToken", saved.Token);
        Assert.AreEqual(user.Id, saved.User.Id);
        Assert.AreEqual(user.Email, saved.User.Email);
        Assert.AreEqual(user.Role, saved.User.Role);
        Assert.IsNotNull(queries.GetByToken("SecondToken"));
        Assert.IsNull(queries.GetByToken("firsttoken"));
        Assert.IsNull(queries.GetByToken("FirstToken "));
        Assert.IsNull(queries.GetByToken("missing"));
        Assert.AreEqual(2, read.Sessions.Count());
        Assert.AreEqual(1, read.Users.Count());
    }

    [TestMethod]
    public void RemovePersistsOnlySelectedSessionRemoval()
    {
        using var database = new RepositoryDatabase();
        using (var context = database.NewContext())
        {
            var user = RepositoryDatabase.Player();
            new UserRepository(context).Add(user);
            var repository = new SessionRepository(context);
            repository.Add(new Session("first", user));
            repository.Add(new Session("second", user));
        }

        using (var context = database.NewContext())
        {
            var repository = new SessionRepository(context);
            repository.Remove(repository.GetByToken("first")!);
        }

        using var read = database.NewContext();
        var queries = new SessionRepository(read);
        Assert.IsNull(queries.GetByToken("first"));
        Assert.IsNotNull(queries.GetByToken("second"));
        Assert.AreEqual(1, read.Users.Count());
    }

    [TestMethod]
    public void RemoveByUserIdDeletesEverySessionIncludingDeletedUsersSessions()
    {
        using var database = new RepositoryDatabase();
        var user = RepositoryDatabase.Player();
        using (var context = database.NewContext())
        {
            var users = new UserRepository(context);
            users.Add(user);
            var other = RepositoryDatabase.Player("OtherPlayer");
            users.Add(other);
            var repository = new SessionRepository(context);
            repository.Add(new Session("first", user));
            repository.Add(new Session("second", user));
            repository.Add(new Session("other", other));
            users.Remove(user);
        }

        using (var context = database.NewContext())
        {
            var repository = new SessionRepository(context);
            repository.RemoveByUserId(user.Id);
            repository.RemoveByUserId(user.Id);
            repository.RemoveByUserId(int.MaxValue);
        }

        using var read = database.NewContext();
        Assert.AreEqual("other", read.Sessions.Single().Token);
        Assert.AreEqual(2, read.Users.Count());
    }

    [TestMethod]
    public void DeletedUserCannotBeResolvedByEmailOrExistingSession()
    {
        using var database = new RepositoryDatabase();
        var user = RepositoryDatabase.Player();
        using (var context = database.NewContext())
        {
            var users = new UserRepository(context);
            users.Add(user);
            new SessionRepository(context).Add(new Session("token", user));
            users.Remove(user);
        }

        using var read = database.NewContext();
        Assert.AreEqual(1, read.Sessions.Count());
        Assert.IsNull(new UserRepository(read).GetByEmail(user.Email));
        Assert.IsNull(new SessionRepository(read).GetByToken("token"));
    }
}
