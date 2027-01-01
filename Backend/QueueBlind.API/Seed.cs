using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using QueueBlind.Domain;
using QueueBlind.Infrastructure;

namespace QueueBlind.API;
public static class Seed
{
    public static async Task Run(IServiceProvider sp, IConfiguration config)
    {
        var db = sp.GetRequiredService<QueueDb>();
        var roles = sp.GetRequiredService<RoleManager<IdentityRole>>();
        var users = sp.GetRequiredService<UserManager<ApplicationUser>>();
        foreach (var role in new[] { "Visitor", "Staff", "Administrator" })
            if (!await roles.RoleExistsAsync(role)) await roles.CreateAsync(new IdentityRole(role));
        if (await db.Organizations.AnyAsync()) return;
        var org = new Organization { Name = "QueueBlind Thane Directory" };
        db.Organizations.Add(org);
        var locations = ThaneDirectory.Locations(org.Id);
        db.Locations.AddRange(locations);
        for (int i = 0; i < locations.Length; i++)
        {
            var area = new ServiceArea { LocationId = locations[i].Id, Name = "General service (unverified)", AverageServiceMinutes = 5 };
            db.ServiceAreas.Add(area);
        }
        await db.SaveChangesAsync();
        var password = config["Seed:Password"] ?? throw new InvalidOperationException("Seed password required.");
        foreach (var (email, role) in new[] { ("admin@queueblind.local", "Administrator"), ("staff@queueblind.local", "Staff"), ("visitor@queueblind.local", "Visitor") })
        {
            var user = new ApplicationUser { UserName = email, Email = email, DisplayName = "Demo " + role,
                OrganizationId = role == "Visitor" ? null : org.Id };
            var result = await users.CreateAsync(user, password);
            if (!result.Succeeded) throw new InvalidOperationException(string.Join(", ", result.Errors.Select(e => e.Description)));
            await users.AddToRoleAsync(user, role);
            if (role == "Staff")
            {
                db.UserLocations.Add(new UserLocation { UserId = user.Id, LocationId = locations[0].Id, Assigned = true });
                await db.SaveChangesAsync();
            }
        }
    }
}
