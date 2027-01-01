using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QueueBlind.Domain;
using QueueBlind.Infrastructure;

namespace QueueBlind.API;
public record NamedRequest([Required, MaxLength(100)] string Name);
public record LocationRequest([Required, MaxLength(100)] string Name, [Required, MaxLength(250)] string Address,
    [Required, MaxLength(50)] string Category, [Range(-90, 90)] double Latitude, [Range(-180, 180)] double Longitude);
public record AreaRequest([Required, MaxLength(100)] string Name, [Range(.1, 480)] double AverageServiceMinutes);
public record CounterRequest([Required, MaxLength(100)] string Name, bool Active);
public record StaffCreate([Required, EmailAddress] string Email, [Required, MinLength(12), MaxLength(128)] string Password,
    [Required, MaxLength(100)] string Name, Guid LocationId);
[ApiController, Route("api/admin"), Authorize(Roles = "Administrator")]
public class AdminController(QueueDb db, UserManager<ApplicationUser> users, QueuePublisher publisher) : ControllerBase
{
    private Guid Org => User.Organization() ?? throw new UnauthorizedAccessException();
    private void Audit(string action) => db.AuditLogs.Add(new AuditLog { OrganizationId = Org, ActorId = User.UserId(), Action = action });
    private Task<bool> LocationOwned(Guid id, CancellationToken ct) => db.Locations.AnyAsync(x => x.Id == id && x.OrganizationId == Org, ct);
    private Task<bool> AreaOwned(Guid id, CancellationToken ct) => db.ServiceAreas.AnyAsync(x => x.Id == id && x.Location.OrganizationId == Org, ct);
    [HttpGet("organization")]
    public async Task<IActionResult> Organization(CancellationToken ct) => Ok(await db.Organizations.Where(x => x.Id == Org).Select(x => new { x.Id, x.Name }).SingleOrDefaultAsync(ct));
    [HttpPut("organization")]
    public async Task<IActionResult> Rename(NamedRequest r, CancellationToken ct)
    {
        var org = await db.Organizations.FindAsync([Org], ct);
        if (org is null) return NotFound();
        org.Name = r.Name; Audit("Organization updated"); await db.SaveChangesAsync(ct); return NoContent();
    }
    [HttpPost("locations")]
    public async Task<IActionResult> Location(LocationRequest r, CancellationToken ct)
    {
        var item = new Location { OrganizationId = Org, Name = r.Name, Address = r.Address, Category = r.Category, Latitude = r.Latitude, Longitude = r.Longitude };
        db.Locations.Add(item); Audit("Location created: " + item.Id); await db.SaveChangesAsync(ct); return Ok(new { item.Id });
    }
    [HttpPut("locations/{id:guid}")]
    public async Task<IActionResult> UpdateLocation(Guid id, LocationRequest r, CancellationToken ct)
    {
        var item = await db.Locations.SingleOrDefaultAsync(x => x.Id == id && x.OrganizationId == Org, ct);
        if (item is null) return NotFound();
        item.Name = r.Name; item.Address = r.Address; item.Category = r.Category; item.Latitude = r.Latitude; item.Longitude = r.Longitude;
        Audit("Location updated: " + id); await db.SaveChangesAsync(ct); return NoContent();
    }
    [HttpDelete("locations/{id:guid}")]
    public async Task<IActionResult> DeleteLocation(Guid id, CancellationToken ct)
    {
        var item = await db.Locations.SingleOrDefaultAsync(x => x.Id == id && x.OrganizationId == Org, ct);
        if (item is null) return NotFound();
        var now = DateTimeOffset.UtcNow;
        var areas = await db.ServiceAreas.Where(x => x.LocationId == id).ToListAsync(ct);
        var areaIds = areas.Select(x => x.Id).ToArray();
        foreach (var c in await db.ServiceCounters.Where(x => areaIds.Contains(x.ServiceAreaId)).ToListAsync(ct)) c.DeletedAt = now;
        foreach (var c in await db.CameraDevices.Where(x => areaIds.Contains(x.ServiceAreaId)).ToListAsync(ct)) c.DeletedAt = now;
        foreach (var a in areas) a.DeletedAt = now;
        item.DeletedAt = now; Audit("Location archived: " + id); await db.SaveChangesAsync(ct); return NoContent();
    }
    [HttpPost("locations/{id:guid}/areas")]
    public async Task<IActionResult> Area(Guid id, AreaRequest r, CancellationToken ct)
    {
        if (!await LocationOwned(id, ct)) return NotFound();
        var item = new ServiceArea { LocationId = id, Name = r.Name, AverageServiceMinutes = r.AverageServiceMinutes };
        db.ServiceAreas.Add(item); Audit("Service area created: " + item.Id); await db.SaveChangesAsync(ct); return Ok(new { item.Id });
    }
    [HttpPut("areas/{id:guid}")]
    public async Task<IActionResult> UpdateArea(Guid id, AreaRequest r, CancellationToken ct)
    {
        var item = await db.ServiceAreas.SingleOrDefaultAsync(x => x.Id == id && x.Location.OrganizationId == Org, ct);
        if (item is null) return NotFound();
        item.Name = r.Name; item.AverageServiceMinutes = r.AverageServiceMinutes;
        Audit("Service area updated: " + id); await db.SaveChangesAsync(ct);
        await publisher.Refresh(id, ct); return NoContent();
    }
    [HttpPost("areas/{id:guid}/counters")]
    public async Task<IActionResult> Counter(Guid id, CounterRequest r, CancellationToken ct)
    {
        if (!await AreaOwned(id, ct)) return NotFound();
        var item = new ServiceCounter { ServiceAreaId = id, Name = r.Name, Active = r.Active };
        db.ServiceCounters.Add(item); Audit("Counter created: " + item.Id); await db.SaveChangesAsync(ct); return Ok(new { item.Id });
    }
    [HttpPost("staff")]
    public async Task<IActionResult> Staff(StaffCreate r, CancellationToken ct)
    {
        if (!await LocationOwned(r.LocationId, ct)) return NotFound();
        var user = new ApplicationUser { UserName = r.Email, Email = r.Email, DisplayName = r.Name, OrganizationId = Org };
        var result = await users.CreateAsync(user, r.Password);
        if (!result.Succeeded) return BadRequest(result.Errors.Select(e => e.Description));
        await users.AddToRoleAsync(user, "Staff");
        db.UserLocations.Add(new UserLocation { UserId = user.Id, LocationId = r.LocationId, Assigned = true });
        Audit("Staff created: " + user.Id); await db.SaveChangesAsync(ct); return Ok(new { user.Id });
    }
    [HttpGet("users")]
    public async Task<IActionResult> Users(CancellationToken ct) => Ok(await db.Users.Where(x => x.OrganizationId == Org)
        .Select(x => new { x.Id, x.Email, x.DisplayName }).Take(200).ToListAsync(ct));
    [HttpPut("users/{id}/disabled")]
    public async Task<IActionResult> Disable(string id, [FromBody] bool disabled, CancellationToken ct)
    {
        if (id == User.UserId()) return BadRequest(new { error = "You cannot disable your own account." });
        var user = await db.Users.SingleOrDefaultAsync(x => x.Id == id && x.OrganizationId == Org, ct);
        if (user is null) return NotFound();
        user.LockoutEnabled = true;
        user.LockoutEnd = disabled ? DateTimeOffset.MaxValue : null;
        await users.UpdateSecurityStampAsync(user);
        Audit("User access updated: " + id); await db.SaveChangesAsync(ct); return NoContent();
    }
    [HttpPut("staff/{id}/locations/{location:guid}")]
    public async Task<IActionResult> Assign(string id, Guid location, [FromBody] bool assigned, CancellationToken ct)
    {
        var user = await db.Users.SingleOrDefaultAsync(x => x.Id == id && x.OrganizationId == Org, ct);
        if (user is null || !await users.IsInRoleAsync(user, "Staff") || !await LocationOwned(location, ct)) return NotFound();
        var row = await db.UserLocations.SingleOrDefaultAsync(x => x.UserId == id && x.LocationId == location, ct);
        if (row is null) { row = new UserLocation { UserId = id, LocationId = location }; db.UserLocations.Add(row); }
        row.Assigned = assigned; Audit("Staff assignment updated: " + id); await db.SaveChangesAsync(ct); return NoContent();
    }
    [HttpPost("areas/{id:guid}/cameras")]
    public async Task<IActionResult> Camera(Guid id, NamedRequest r, CancellationToken ct)
    {
        if (!await AreaOwned(id, ct)) return NotFound();
        var key = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var device = new CameraDevice { ServiceAreaId = id, Name = r.Name, KeyHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key))) };
        db.CameraDevices.Add(device); Audit("Camera created: " + device.Id); await db.SaveChangesAsync(ct);
        return Ok(new { device.Id, key });
    }
    [HttpGet("cameras")]
    public async Task<IActionResult> Cameras(CancellationToken ct) => Ok(await db.CameraDevices
        .Where(x => x.ServiceArea.Location.OrganizationId == Org)
        .Select(x => new { x.Id, x.Name, x.ServiceAreaId, x.LastSeenAt, online = x.LastSeenAt > DateTimeOffset.UtcNow.AddMinutes(-5) }).Take(200).ToListAsync(ct));
    [HttpGet("reports")]
    public async Task<IActionResult> Reports(CancellationToken ct) => Ok(await db.VisitorReports
        .Where(x => x.Observation.ServiceArea.Location.OrganizationId == Org)
        .OrderByDescending(x => x.CreatedAt).Take(100)
        .Select(x => new { x.Id, x.Status, x.WaitMinutes, x.Observation.Count, x.Observation.ServiceAreaId }).ToListAsync(ct));
    [HttpPut("reports/{id:guid}")]
    public async Task<IActionResult> Moderate(Guid id, [FromBody] string status, CancellationToken ct)
    {
        if (status is not ("Accepted" or "Rejected")) return BadRequest();
        var r = await db.VisitorReports.Include(x => x.Observation).SingleOrDefaultAsync(x => x.Id == id && x.Observation.ServiceArea.Location.OrganizationId == Org, ct);
        if (r is null) return NotFound();
        r.Status = status; Audit("Report moderated: " + id + " " + status); await db.SaveChangesAsync(ct);
        await publisher.Refresh(r.Observation.ServiceAreaId, ct); return NoContent();
    }
    [HttpGet("audit")]
    public async Task<IActionResult> AuditLog(CancellationToken ct) => Ok(await db.AuditLogs.Where(x => x.OrganizationId == Org)
        .OrderByDescending(x => x.CreatedAt).Take(200).ToListAsync(ct));
    [HttpGet("analytics")]
    public async Task<IActionResult> Analytics(CancellationToken ct) => Ok(await db.WaitPredictions
        .Where(x => x.ServiceArea.Location.OrganizationId == Org).GroupBy(x => x.ServiceAreaId)
        .Select(g => new { areaId = g.Key, predictions = g.Count(), meanMinutes = g.Average(x => x.Minutes),
            meanAbsoluteError = g.Where(x => x.ActualMinutes != null).Average(x => (double?)Math.Abs(x.Minutes - x.ActualMinutes!.Value)) }).ToListAsync(ct));
}
