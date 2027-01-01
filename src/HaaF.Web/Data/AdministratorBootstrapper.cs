using Microsoft.AspNetCore.Identity;

namespace HaaF.Web.Data;

public sealed class AdministratorBootstrapper(
    RoleManager<IdentityRole<Guid>> roles,
    UserManager<HaaFUser> users)
{
    public async Task<IdentityResult> CreateFirstAdministratorAsync(
        string username,
        string email,
        string password)
    {
        var existingUser = await users.FindByNameAsync(username);
        if (existingUser is not null)
        {
            return await users.IsInRoleAsync(existingUser, "Administrator")
                ? IdentityResult.Success
                : IdentityResult.Failed(new IdentityError
                {
                    Code = "BootstrapExistingAccount",
                    Description = "Bootstrap will not grant administrator privileges to an existing account."
                });
        }

        var role = await roles.FindByNameAsync("Administrator");
        if (role is null)
        {
            var roleResult = await roles.CreateAsync(new IdentityRole<Guid>
            {
                Id = Guid.NewGuid(),
                Name = "Administrator",
                NormalizedName = "ADMINISTRATOR"
            });
            if (!roleResult.Succeeded)
            {
                return roleResult;
            }
        }

        var user = new HaaFUser
        {
            Id = Guid.NewGuid(),
            UserName = username,
            Email = email,
            EmailConfirmed = true
        };

        var createResult = await users.CreateAsync(user, password);
        if (!createResult.Succeeded)
        {
            return createResult;
        }

        var addRoleResult = await users.AddToRoleAsync(user, "Administrator");
        if (!addRoleResult.Succeeded)
        {
            await users.DeleteAsync(user);
            return addRoleResult;
        }

        return IdentityResult.Success;
    }
}
