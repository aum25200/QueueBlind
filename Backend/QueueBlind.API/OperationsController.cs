using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using QueueBlind.Domain;
using QueueBlind.Infrastructure;

namespace QueueBlind.API;
[ApiController, Route("api")]
public class OperationsController(QueueDb db, QueueService queues, QueuePublisher publisher) : ControllerBase
{
    [Authorize(Roles = "Staff,Administrator"), HttpGet("staff/locations")]
    public async Task<IActionResult> Assigned(CancellationToken ct)
    {
        var org = User.Organization();
        return Ok(await db.Locations.Where(x => x.OrganizationId == org &&
            (User.IsInRole("Administrator") || db.UserLocations.Any(u => u.UserId == User.UserId() && u.LocationId == x.Id && u.Assigned)))
            .Select(x => new { x.Id, x.Name, areas = x.Areas.Select(a => new { a.Id, a.Name, a.AverageServiceMinutes,
                counters = a.Counters.Select(c => new { c.Id, c.Name, c.Active }) }) }).ToListAsync(ct));
    }
    [Authorize(Roles = "Staff,Administrator"), HttpPut("areas/{id:guid}/duration")]
    public async Task<IActionResult> Duration(Guid id, [FromBody, Range(.1, 480)] double minutes, CancellationToken ct)
    {
        if (!await Access.CanManageArea(db, User, id, ct)) return Forbid();
        var a = await db.ServiceAreas.SingleAsync(x => x.Id == id, ct);
        a.AverageServiceMinutes = minutes; await db.SaveChangesAsync(ct); await publisher.Refresh(id, ct); return NoContent();
    }
    [Authorize(Roles = "Staff,Administrator"), HttpPut("areas/{id:guid}/departure-rate")]
    public async Task<IActionResult> DepartureRate(Guid id, [FromBody, Range(0, 1000)] double? rate, CancellationToken ct)
    {
        if (!await Access.CanManageArea(db, User, id, ct)) return Forbid();
        var a = await db.ServiceAreas.SingleAsync(x => x.Id == id, ct);
        a.DepartureRatePerMinute = rate; await db.SaveChangesAsync(ct); await publisher.Refresh(id, ct); return NoContent();
    }
    [Authorize(Roles = "Staff,Administrator"), HttpGet("staff/cameras")]
    public async Task<IActionResult> StaffCameras(CancellationToken ct)
    {
        var org = User.Organization();
        return Ok(await db.CameraDevices.Where(x => x.ServiceArea.Location.OrganizationId == org &&
            (User.IsInRole("Administrator") || db.UserLocations.Any(u => u.UserId == User.UserId() &&
             u.LocationId == x.ServiceArea.LocationId && u.Assigned)))
            .Select(x => new { x.Id, x.Name, x.ServiceAreaId, x.LastSeenAt, online = x.LastSeenAt > DateTimeOffset.UtcNow.AddMinutes(-5) }).ToListAsync(ct));
    }
    [Authorize(Roles = "Staff,Administrator"), HttpPut("areas/{id:guid}/counters/{counter:guid}")]
    public async Task<IActionResult> Counter(Guid id, Guid counter, [FromBody] bool active, CancellationToken ct)
    {
        if (!await Access.CanManageArea(db, User, id, ct)) return Forbid();
        var c = await db.ServiceCounters.SingleOrDefaultAsync(x => x.Id == counter && x.ServiceAreaId == id, ct);
        if (c is null) return NotFound();
        c.Active = active; await db.SaveChangesAsync(ct); await publisher.Refresh(id, ct); return NoContent();
    }
    [Authorize(Roles = "Staff,Administrator"), HttpPut("predictions/{id:guid}/actual")]
    public async Task<IActionResult> Actual(Guid id, [FromBody, Range(0, 1440)] double minutes, CancellationToken ct)
    {
        var p = await db.WaitPredictions.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (p is null || !await Access.CanManageArea(db, User, p.ServiceAreaId, ct)) return NotFound();
        p.ActualMinutes = minutes; await db.SaveChangesAsync(ct); return NoContent();
    }
    [HttpPost("camera/{id:guid}/observations"), EnableRateLimiting("device")]
    public async Task<IActionResult> Camera(Guid id, CameraRequest request, CancellationToken ct)
    {
        var key = Request.Headers["X-Device-Key"].ToString();
        var device = await db.CameraDevices.SingleOrDefaultAsync(x => x.Id == id, ct);
        if (device is null || key.Length != 64 || !CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(device.KeyHash), Encoding.UTF8.GetBytes(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key))))))
            return Unauthorized();
        var now = DateTimeOffset.UtcNow;
        if (request.ObservedAt < now.AddMinutes(-5) || request.ObservedAt > now.AddMinutes(1)) return BadRequest(new { error = "Invalid observation timestamp" });
        var obs = new QueueObservation { ServiceAreaId = device.ServiceAreaId, Source = Source.Camera, Count = request.Count,
            Quality = request.Quality, ObservedAt = request.ObservedAt.ToUniversalTime(), ActorId = id.ToString() };
        device.LastSeenAt = now;
        db.QueueObservations.Add(obs); db.DetectionEvents.Add(new DetectionEvent { CameraDeviceId = id, ObservationId = obs.Id });
        await db.SaveChangesAsync(ct);
        return Ok(await publisher.Refresh(device.ServiceAreaId, ct));
    }
    [HttpGet("areas/{id:guid}/status")]
    public async Task<IActionResult> Status(Guid id, CancellationToken ct)
    {
        if (!await db.ServiceAreas.AnyAsync(x => x.Id == id, ct)) return NotFound();
        return Ok(await queues.Read(id, ct));
    }
    [HttpGet("areas/{id:guid}/predictions")]
    public async Task<IActionResult> Predictions(Guid id, CancellationToken ct) => Ok(await db.WaitPredictions
        .Where(x => x.ServiceAreaId == id && x.ServiceArea.DeletedAt == null && x.ServiceArea.Location.DeletedAt == null).OrderByDescending(x => x.CreatedAt).Take(100)
        .Select(x => new { x.Id, x.Minutes, x.ActualMinutes, x.CreatedAt }).ToListAsync(ct));
}
