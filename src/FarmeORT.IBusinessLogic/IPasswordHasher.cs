namespace FarmeORT.IBusinessLogic;

public interface IPasswordHasher
{
    string Hash(string plaintextPassword);
    bool Verify(string plaintextPassword, string passwordHash);
}
