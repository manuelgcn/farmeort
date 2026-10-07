using FarmeORT.IBusinessLogic;

namespace FarmeORT.BusinessLogic.Tests;

[TestClass]
public sealed class IdentityPasswordHasherTests
{
    [TestMethod]
    public void HashStoresSaltedCredentialThatVerifiesOriginalPassword()
    {
        IPasswordHasher hasher = new IdentityPasswordHasher();
        const string plaintext = "ValidPassword#123";
        var hash = hasher.Hash(plaintext);
        Assert.AreNotEqual(plaintext, hash);
        Assert.AreNotEqual(hash, hasher.Hash(plaintext));
        Assert.IsTrue(hasher.Verify(plaintext, hash));
    }
    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("not-a-hash")]
    [DataRow("ValidPassword#123")]
    [DataRow("AQ==")]
    [DataRow("/w==")]
    public void MalformedStoredHashFailsSafely(string? storedHash)
    {
        Assert.IsFalse(new IdentityPasswordHasher().Verify("ValidPassword#123", storedHash!));
    }
    [TestMethod]
    public void ValidOlderIdentityHashAuthenticatesWithoutRehashing()
    {
        var legacy = new Microsoft.AspNetCore.Identity.PasswordHasher<object>(
            Microsoft.Extensions.Options.Options.Create(new Microsoft.AspNetCore.Identity.PasswordHasherOptions
            {
                CompatibilityMode = Microsoft.AspNetCore.Identity.PasswordHasherCompatibilityMode.IdentityV2,
            }));
        var hash = legacy.HashPassword(new object(), "ValidPassword#123");
        Assert.IsTrue(new IdentityPasswordHasher().Verify("ValidPassword#123", hash));
    }
}
