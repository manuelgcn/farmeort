using Microsoft.AspNetCore.Identity;

namespace FarmeORT.BusinessLogic;

public sealed class IdentityPasswordHasher : IBusinessLogic.IPasswordHasher
{
    private readonly PasswordHasher<object> hasher = new();
    private readonly object subject = new();

    public string Hash(string plaintextPassword) => hasher.HashPassword(subject, plaintextPassword);

    public bool Verify(string plaintextPassword, string passwordHash) =>
        hasher.VerifyHashedPassword(subject, passwordHash, plaintextPassword) == PasswordVerificationResult.Success;
}
