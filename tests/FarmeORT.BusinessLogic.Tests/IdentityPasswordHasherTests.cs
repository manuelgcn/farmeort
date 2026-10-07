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
}
