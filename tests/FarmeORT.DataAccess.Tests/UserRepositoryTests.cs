using FarmeORT.Domain;
using FarmeORT.Exceptions;

using Microsoft.EntityFrameworkCore;

namespace FarmeORT.DataAccess.Tests;

[TestClass]
public sealed class UserRepositoryTests
{
    [TestMethod]
    public async Task StaleProfileSaveCannotCommitAfterAnEloChange()
    {
        using var database = new RepositoryDatabase();
        var user = RepositoryDatabase.Player();
        using (var seed = database.NewContext())
        {
            new UserRepository(seed).Add(user);
        }

        using var first = database.NewContext();
        using var stale = database.NewContext();
        var current = new UserRepository(first).GetById(user.Id)!;
        var outdated = new UserRepository(stale).GetById(user.Id)!;
        current.Elo = 1216;
        new UserRepository(first).Update(current);
        outdated.Name = "Cambio de perfil obsoleto";

        await Assert.ThrowsExactlyAsync<ConcurrentModificationException>(() => stale.SaveChangesAsync());

        using var read = database.NewContext();
        var saved = new UserRepository(read).GetById(user.Id)!;
        Assert.AreEqual(1216, saved.Elo);
        Assert.AreEqual(user.Name, saved.Name);
    }

    [TestMethod]
    public async Task ProfileEloAndSoftDeleteWritesRenewUserToken()
    {
        using var database = new RepositoryDatabase();
        var user = RepositoryDatabase.Player();
        using (var context = database.NewContext())
        {
            var repository = new UserRepository(context);
            repository.Add(user);
            var initialToken = user.ConcurrencyToken;
            Assert.AreNotEqual(Guid.Empty, initialToken);
            user.Name = "Perfil actualizado";
            repository.Update(user);
            var profileToken = user.ConcurrencyToken;
            Assert.AreNotEqual(initialToken, profileToken);
            user.Elo = 1500;
            await context.SaveChangesAsync();
            var eloToken = user.ConcurrencyToken;
            Assert.AreNotEqual(profileToken, eloToken);
            repository.Remove(user);
            Assert.AreNotEqual(eloToken, user.ConcurrencyToken);
        }

        using var read = database.NewContext();
        var saved = read.Users.Single(u => u.Id == user.Id);
        Assert.AreEqual(user.ConcurrencyToken, saved.ConcurrencyToken);
        Assert.AreEqual("Perfil actualizado", saved.Name);
        Assert.AreEqual(1500, saved.Elo);
        Assert.IsTrue(saved.IsDeleted);
    }

    [TestMethod]
    public void SessionAndRepertoireWritesDoNotRenewUnchangedUserToken()
    {
        using var database = new RepositoryDatabase();
        var user = RepositoryDatabase.Player();
        var skill = RepositoryDatabase.Skill();
        using (var seed = database.NewContext())
        {
            seed.AddRange(user, skill);
            seed.SaveChanges();
        }

        var originalToken = user.ConcurrencyToken;
        using (var context = database.NewContext())
        {
            new SessionRepository(context).Add(new Session("SessionToken", user));
            new PlayerSkillRepository(context).Add(new PlayerSkill(user, skill, 3, DateOnly.FromDateTime(DateTime.Today)));
        }

        using var read = database.NewContext();
        Assert.AreEqual(originalToken, read.Users.Single(u => u.Id == user.Id).ConcurrencyToken);
        Assert.AreEqual(1, read.Sessions.Count());
        Assert.AreEqual(1, read.PlayerSkills.Count());
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void DetachedUserWriteRejectsStaleVersionWithoutChangingProfileOrDeletion(bool delete)
    {
        using var database = new RepositoryDatabase();
        var user = RepositoryDatabase.Player();
        using (var seed = database.NewContext())
        {
            new UserRepository(seed).Add(user);
        }

        Guid currentToken;
        using (var first = database.NewContext())
        {
            var repository = new UserRepository(first);
            var current = repository.GetById(user.Id)!;
            current.Elo = 1216;
            current.Name = "Nombre vigente";
            repository.Update(current);
            currentToken = current.ConcurrencyToken;
        }

        using var stale = database.NewContext();
        var staleRepository = new UserRepository(stale);
        user.Name = "Perfil obsoleto";
        Assert.ThrowsExactly<ConcurrentModificationException>(() =>
        {
            if (delete)
            {
                staleRepository.Remove(user);
            }
            else
            {
                staleRepository.Update(user);
            }
        });
        using var read = database.NewContext();
        var saved = read.Users.Single(u => u.Id == user.Id);
        Assert.AreEqual(currentToken, saved.ConcurrencyToken);
        Assert.AreEqual("Nombre vigente", saved.Name);
        Assert.AreEqual(1216, saved.Elo);
        Assert.IsFalse(saved.IsDeleted);
    }

    [TestMethod]
    public void AddPersistsGeneratedIdentityAndAllUserData()
    {
        using var database = new RepositoryDatabase();
        var user = RepositoryDatabase.Player();
        using (var context = database.NewContext())
        {
            new UserRepository(context).Add(user);
        }

        using var read = database.NewContext();
        var repository = new UserRepository(read);
        var saved = repository.GetById(user.Id)!;
        Assert.IsGreaterThan(0, user.Id);
        Assert.AreEqual(user.Name, saved.Name);
        Assert.AreEqual(user.LastName, saved.LastName);
        Assert.AreEqual(user.Email, saved.Email);
        Assert.AreEqual(user.Nickname, saved.Nickname);
        Assert.AreEqual(user.PasswordHash, saved.PasswordHash);
        Assert.AreEqual(user.BirthDate, saved.BirthDate);
        Assert.AreEqual(Role.Player, saved.Role);
        Assert.AreEqual(User.InitialElo, saved.Elo);
        Assert.IsFalse(saved.IsDeleted);
        Assert.AreSame(saved, repository.GetByEmail(user.Email.ToUpperInvariant()));
        Assert.IsNull(repository.GetById(user.Id + 1));
        Assert.IsNull(repository.GetByEmail("missing@example.com"));
    }

    [TestMethod]
    public void FiltersCombineCaseInsensitiveContainsAndExcludeDeletedUsers()
    {
        using var database = new RepositoryDatabase();
        using (var context = database.NewContext())
        {
            var repository = new UserRepository(context);
            repository.Add(RepositoryDatabase.Player());
            var other = RepositoryDatabase.Player("OtherPlayer");
            other.LastName = "Rodriguez";
            repository.Add(other);
            var deleted = RepositoryDatabase.Player("PlayerDeleted");
            repository.Add(deleted);
            repository.Remove(deleted);
        }

        using var read = database.NewContext();
        var queries = new UserRepository(read);
        Assert.HasCount(2, queries.GetAll(user => true).ToArray());
        Assert.IsEmpty(queries.GetAll(user => false));
        var name = "uA";
        var lastName = "PeSs";
        var nickname = "YeRo";
        var matches = queries.GetAll(user =>
            user.Name.ToUpper().Contains(name.ToUpper()) &&
            user.LastName.ToUpper().Contains(lastName.ToUpper()) &&
            user.Nickname.ToUpper().Contains(nickname.ToUpper())).ToArray();
        Assert.HasCount(1, matches);
        Assert.AreEqual("PlayerOne", matches[0].Nickname);
    }

    [TestMethod]
    public void UpdatePersistsDetachedUserChanges()
    {
        using var database = new RepositoryDatabase();
        var user = RepositoryDatabase.Player();
        using (var context = database.NewContext())
        {
            new UserRepository(context).Add(user);
        }

        user.Name = "Ana";
        user.LastName = "Garcia";
        user.Email = "updated@example.com";
        user.Nickname = "UpdatedPlayer";
        user.PasswordHash = RepositoryDatabase.TestPasswordHash + "updated";
        user.BirthDate = new DateTime(1995, 2, 3);
        user.Role = Role.Organizer;
        user.Elo = 1500;
        using (var context = database.NewContext())
        {
            new UserRepository(context).Update(user);
        }

        using var read = database.NewContext();
        var saved = new UserRepository(read).GetById(user.Id)!;
        Assert.AreEqual(user.Name, saved.Name);
        Assert.AreEqual(user.LastName, saved.LastName);
        Assert.AreEqual(user.Email, saved.Email);
        Assert.AreEqual(user.Nickname, saved.Nickname);
        Assert.AreEqual(user.PasswordHash, saved.PasswordHash);
        Assert.AreEqual(user.BirthDate, saved.BirthDate);
        Assert.AreEqual(user.Role, saved.Role);
        Assert.AreEqual(user.Elo, saved.Elo);
    }

    [TestMethod]
    public void SoftDeleteHidesUserButRetainsRowAndCaseInsensitiveUniqueness()
    {
        using var database = new RepositoryDatabase();
        var deleted = RepositoryDatabase.Player();
        var active = RepositoryDatabase.Player("OtherPlayer");
        using (var context = database.NewContext())
        {
            var repository = new UserRepository(context);
            repository.Add(deleted);
            repository.Add(active);
            repository.Remove(deleted);
            repository.Remove(deleted);
        }

        using var read = database.NewContext();
        var queries = new UserRepository(read);
        Assert.IsTrue(read.Users.Single(user => user.Id == deleted.Id).IsDeleted);
        Assert.AreEqual(2, read.Users.Count());
        Assert.IsNull(queries.GetById(deleted.Id));
        Assert.AreEqual(deleted.Email, queries.GetByIdIncludingDeleted(deleted.Id)!.Email);
        Assert.IsNull(queries.GetByEmail(deleted.Email));
        Assert.AreEqual(active.Id, queries.GetAll(user => true).Single().Id);
        Assert.IsTrue(queries.ExistsByEmail(deleted.Email.ToUpperInvariant()));
        Assert.IsTrue(queries.ExistsByNickname(deleted.Nickname.ToUpperInvariant()));
        Assert.IsTrue(queries.ExistsByEmail(deleted.Email, active.Id));
        Assert.IsTrue(queries.ExistsByNickname(deleted.Nickname, active.Id));
        Assert.IsFalse(queries.ExistsByEmail(deleted.Email, deleted.Id));
        Assert.IsFalse(queries.ExistsByNickname(deleted.Nickname, deleted.Id));
        Assert.IsFalse(queries.ExistsByEmail("unknown@example.com"));
        Assert.IsFalse(queries.ExistsByNickname("Unknown"));
    }

    // Simula dos pedidos simultáneos que pasaron el chequeo del servicio: el índice único rechaza el segundo.
    [TestMethod]
    [DataRow("email", false)]
    [DataRow("nickname", false)]
    [DataRow("email", true)]
    [DataRow("nickname", true)]
    public void WriteOfUniqueFieldSavedConcurrentlyThrowsItsConflict(string field, bool update)
    {
        using var database = new RepositoryDatabase();
        var other = RepositoryDatabase.Player("OtherPlayer");
        using (var context = database.NewContext())
        {
            new UserRepository(context).Add(RepositoryDatabase.Player());
            if (update)
            {
                new UserRepository(context).Add(other);
            }
        }

        if (field == "email")
        {
            other.Email = "PlayerOne@example.com";
        }
        else
        {
            other.Nickname = "PlayerOne";
        }

        using var write = database.NewContext();
        var repository = new UserRepository(write);
        var error = Assert.Throws<BusinessRuleException>(() =>
        {
            if (update)
            {
                repository.Update(other);
            }
            else
            {
                repository.Add(other);
            }
        });
        Assert.AreEqual(field == "email" ? typeof(EmailAlreadyInUseException) : typeof(NicknameAlreadyInUseException), error.GetType());
        Assert.AreEqual(field == "email" ? "El email ya está en uso." : "El nickname ya está en uso.", error.Message);
    }

    [TestMethod]
    public void PasswordHashMappingIsRequiredAndSupportsIdentityHashes()
    {
        using var database = new RepositoryDatabase();
        using var context = database.NewContext();
        var entity = context.Model.FindEntityType(typeof(User))!;
        var hash = entity.FindProperty(nameof(User.PasswordHash))!;

        Assert.AreEqual(512, hash.GetMaxLength());
        Assert.IsFalse(hash.IsNullable);
        Assert.AreEqual("PasswordHash", hash.GetColumnName());
        Assert.IsNull(entity.FindProperty("Password"));
    }

    [TestMethod]
    public void LongHashReloadsUnchangedWithoutPlaintextPolicyValidation()
    {
        using var database = new RepositoryDatabase();
        var user = RepositoryDatabase.Player();
        var hash = RepositoryDatabase.TestPasswordHash;
        Assert.ThrowsExactly<FarmeORT.Exceptions.ValidationException>(() => PasswordPolicy.Validate(hash));
        user.PasswordHash = hash;
        using (var write = database.NewContext())
        {
            new UserRepository(write).Add(user);
        }

        using var read = database.NewContext();
        var reloaded = new UserRepository(read).GetById(user.Id)!;

        Assert.AreNotSame(user, reloaded);
        Assert.AreEqual(hash, reloaded.PasswordHash);
    }

}