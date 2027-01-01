using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using QueueBlind.Domain;
using QueueBlind.Infrastructure;

namespace QueueBlind.API;
public static class Bootstrap
{
    public static async Task Run(IServiceProvider sp, IConfiguration config)
    {
        var db = sp.GetRequiredService<QueueDb>();
        var roles = sp.GetRequiredService<RoleManager<IdentityRole>>();
        var users = sp.GetRequiredService<UserManager<ApplicationUser>>();
        foreach (var role in new[] { "Visitor", "Staff", "Administrator" })
            if (!await roles.RoleExistsAsync(role)) await roles.CreateAsync(new IdentityRole(role));
        var email = config["Bootstrap:AdminEmail"]!;
        if (await users.FindByEmailAsync(email) is not null) return;
        var password = config["Bootstrap:AdminPassword"] ?? throw new InvalidOperationException("Bootstrap password required.");
        var name = config["Bootstrap:Organization"] ?? throw new InvalidOperationException("Bootstrap organization required.");
        await using var tx = await db.Database.BeginTransactionAsync();
        var org = new Organization { Name = name };
        db.Organizations.Add(org);
        await db.SaveChangesAsync();
        var user = new ApplicationUser { UserName = email, Email = email, DisplayName = "Administrator", OrganizationId = org.Id };
        var result = await users.CreateAsync(user, password);
        if (!result.Succeeded) throw new InvalidOperationException(string.Join(", ", result.Errors.Select(x => x.Description)));
        var roleResult = await users.AddToRoleAsync(user, "Administrator");
        if (!roleResult.Succeeded) throw new InvalidOperationException("Could not assign administrator role.");
        await tx.CommitAsync();
    }
}
