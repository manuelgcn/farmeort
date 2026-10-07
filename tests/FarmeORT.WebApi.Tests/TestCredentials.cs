using FarmeORT.BusinessLogic;

namespace FarmeORT.WebApi.Tests;

internal static class TestCredentials
{
    public const string Password = "ValidPassword#123";
    public static readonly string PasswordHash = new IdentityPasswordHasher().Hash(Password);
}