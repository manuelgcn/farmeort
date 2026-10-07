using FarmeORT.Domain;
using FarmeORT.IBusinessLogic;
using FarmeORT.IBusinessLogic;
using FarmeORT.IDataAccess;

namespace FarmeORT.WebApi.Bootstrap;

public static class AdministratorBootstrap
{
    // Seed idempotente: conserva también las identidades dadas de baja.
    // El organizador existe para poder crear torneos hasta que 2.1 permita asignar roles por la API.
    public static void Seed(IUserRepository users, IUserService userService)
    {
        if (!users.ExistsByEmail("admin@farmeort.local"))
        {
            userService.Create(new UserCreation(
                "Admin", "FarmeORT", "admin@farmeort.local", "AdminFarmeORT", "AdminPassword#123",
                new DateTime(1990, 1, 1), Role.Administrator));
        }

        if (!users.ExistsByEmail("organizador@farmeort.local"))
        {
            userService.Create(new UserCreation(
                "Organizador", "FarmeORT", "organizador@farmeort.local", "OrganizaFarmeORT", "OrganizerPassword#123",
                new DateTime(1990, 1, 1), Role.Organizer));
        }
    }
}