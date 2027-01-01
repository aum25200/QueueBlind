using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using QueueBlind.Infrastructure;
using QueueBlind.Domain;

namespace QueueBlind.API;

public record RegisterRequest([Required, EmailAddress, MaxLength(254)] string Email,
    [Required, MinLength(12), MaxLength(128)] string Password, [Required, MaxLength(100)] string Name);
public record LoginRequest([Required, EmailAddress] string Email, [Required, MaxLength(128)] string Password);
[ApiController, Route("api/auth"), EnableRateLimiting("auth")]
public class AuthController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn,
    TokenService tokens, QueueDb db) : ControllerBase
{
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        var user = new ApplicationUser { UserName = request.Email, Email = request.Email, DisplayName = request.Name };
        var result = await users.CreateAsync(user, request.Password);
        if (!result.Succeeded) return BadRequest(new { errors = result.Errors.Select(e => e.Description) });
        await users.AddToRoleAsync(user, "Visitor");
        return Ok(await Session(user));
    }
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var user = await users.FindByEmailAsync(request.Email);
        if (user is null || !(await signIn.CheckPasswordSignInAsync(user, request.Password, true)).Succeeded)
            return Unauthorized(new { error = "Invalid credentials" });
        return Ok(await Session(user));
    }
    private async Task<object> Session(ApplicationUser user)
    {
        var roles = await users.GetRolesAsync(user);
        return new { token = tokens.Issue(user, roles), name = user.DisplayName, roles, user.Id };
    }
    [Authorize, HttpGet("profile")]
    public async Task<IActionResult> Profile()
    {
        var user = await users.FindByIdAsync(User.UserId());
        if (user is null) return NotFound();
        return Ok(new { user.Id, user.Email, user.DisplayName, user.OrganizationId, roles = await users.GetRolesAsync(user) });
    }
    [Authorize, HttpGet("saved")]
    public async Task<IActionResult> Saved(CancellationToken ct) => Ok(await db.UserLocations.AsNoTracking()
        .Where(x => x.UserId == User.UserId() && x.Saved).Select(x => x.LocationId).ToListAsync(ct));
    [Authorize, HttpPut("saved/{id:guid}")]
    public async Task<IActionResult> Save(Guid id, [FromQuery] bool saved, CancellationToken ct)
    {
        if (!await db.Locations.AnyAsync(x => x.Id == id, ct)) return NotFound();
        var row = await db.UserLocations.SingleOrDefaultAsync(x => x.UserId == User.UserId() && x.LocationId == id, ct);
        if (row is null) { row = new UserLocation { UserId = User.UserId(), LocationId = id }; db.UserLocations.Add(row); }
        row.Saved = saved;
        await db.SaveChangesAsync(ct);
        return NoContent();
    }
    [Authorize, HttpGet("notifications")]
    public async Task<IActionResult> Notifications(CancellationToken ct) => Ok(await db.Notifications.AsNoTracking()
        .Where(x => x.UserId == User.UserId()).OrderByDescending(x => x.CreatedAt).Take(100).ToListAsync(ct));
    [Authorize, HttpPut("notifications/{id:guid}/read")]
    public async Task<IActionResult> Read(Guid id, CancellationToken ct)
    {
        var n = await db.Notifications.SingleOrDefaultAsync(x => x.Id == id && x.UserId == User.UserId(), ct);
        if (n is null) return NotFound();
        n.Read = true; await db.SaveChangesAsync(ct); return NoContent();
    }
    [Authorize, HttpGet("alerts")]
    public async Task<IActionResult> Alerts(CancellationToken ct) => Ok(await db.QueueSubscriptions.AsNoTracking()
        .Where(x => x.UserId == User.UserId()).Select(x => new { x.Id, x.ServiceAreaId, x.Threshold }).ToListAsync(ct));
    [Authorize, HttpPut("alerts/{id:guid}")]
    public async Task<IActionResult> Alert(Guid id, [FromBody, Range(1, 10000)] int threshold, CancellationToken ct)
    {
        if (!await db.ServiceAreas.AnyAsync(x => x.Id == id, ct)) return NotFound();
        var row = await db.QueueSubscriptions.IgnoreQueryFilters().SingleOrDefaultAsync(x => x.UserId == User.UserId() && x.ServiceAreaId == id, ct);
        if (row is null) { row = new QueueSubscription { UserId = User.UserId(), ServiceAreaId = id }; db.QueueSubscriptions.Add(row); }
        row.DeletedAt = null; row.Threshold = threshold; row.Triggered = false;
        await db.SaveChangesAsync(ct); return NoContent();
    }
    [Authorize, HttpDelete("alerts/{id:guid}")]
    public async Task<IActionResult> RemoveAlert(Guid id, CancellationToken ct)
    {
        var row = await db.QueueSubscriptions.SingleOrDefaultAsync(x => x.UserId == User.UserId() && x.ServiceAreaId == id, ct);
        if (row is null) return NotFound();
        row.DeletedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct); return NoContent();
    }
}
