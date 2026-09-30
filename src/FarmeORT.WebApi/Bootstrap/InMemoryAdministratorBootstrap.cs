using FarmeORT.Domain;
using FarmeORT.IDataAccess;

namespace FarmeORT.WebApi.Bootstrap;

public static class InMemoryAdministratorBootstrap
{
    // Temporal para el entorno académico en memoria; reemplazar con el seed persistente de EF.
    public static void Seed(IUserRepository users) => users.Add(new User(
        "Admin", "FarmeORT", "admin@farmeort.local", "AdminFarmeORT", "AdminPassword#123",
        new DateTime(1990, 1, 1), Role.Administrator));
}