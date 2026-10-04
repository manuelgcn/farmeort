using FarmeORT.Domain;
using FarmeORT.IDataAccess;

namespace FarmeORT.WebApi.Bootstrap;

public static class InMemoryAdministratorBootstrap
{
    // Seed idempotente: conserva también las identidades dadas de baja.
    // El organizador existe para poder crear torneos hasta que 2.1 permita asignar roles por la API.
    public static void Seed(IUserRepository users)
    {
        if (!users.ExistsByEmail("admin@farmeort.local"))
        {
            users.Add(new User(
                "Admin", "FarmeORT", "admin@farmeort.local", "AdminFarmeORT", "AdminPassword#123",
                new DateTime(1990, 1, 1), Role.Administrator));
        }

        if (!users.ExistsByEmail("organizador@farmeort.local"))
        {
            users.Add(new User(
                "Organizador", "FarmeORT", "organizador@farmeort.local", "OrganizaFarmeORT", "OrganizerPassword#123",
                new DateTime(1990, 1, 1), Role.Organizer));
        }
    }
}