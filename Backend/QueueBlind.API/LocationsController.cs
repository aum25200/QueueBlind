using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using QueueBlind.Domain;
using QueueBlind.Infrastructure;

namespace QueueBlind.API;

public record ReportRequest([Range(0, 10000)] int Count, [Range(0, 1440)] double? WaitMinutes);
public record StaffRequest([Range(0, 10000)] int Count);
public record CameraRequest([Range(0, 10000)] int Count, [Range(0.01, 1)] double Quality, DateTimeOffset ObservedAt);
[ApiController, Route("api/locations")]
public class LocationsController(QueueDb db, QueueService queues, QueuePublisher publisher) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? search, [FromQuery] string? category,
        [FromQuery] string? sort = null,
        [FromQuery, Range(-90, 90)] double? latitude = null, [FromQuery, Range(-180, 180)] double? longitude = null,
        [FromQuery, Range(1, 100000)] int page = 1, [FromQuery, Range(1, 100)] int size = 20, CancellationToken ct = default)
    {
        if (latitude.HasValue != longitude.HasValue) return BadRequest(new { error = "Provide both latitude and longitude." });
        var q = db.Locations.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search)) q = q.Where(x => EF.Functions.ILike(x.Name, "%" + search + "%") || EF.Functions.ILike(x.Address, "%" + search + "%"));
        if (!string.IsNullOrWhiteSpace(category)) q = q.Where(x => x.Category == category);
        var total = await q.CountAsync(ct);
        IOrderedQueryable<Location> ordered;
        if (sort == "wait")
        {
            var cutoff = DateTimeOffset.UtcNow.AddMinutes(-30);
            ordered = q.OrderBy(x => db.WaitPredictions.Where(p => p.ServiceArea.LocationId == x.Id && p.CreatedAt >= cutoff &&
                    !db.WaitPredictions.Any(n => n.ServiceAreaId == p.ServiceAreaId && n.CreatedAt > p.CreatedAt) &&
                    !db.QueueSnapshots.Any(s => s.ServiceAreaId == p.ServiceAreaId && s.Congestion == "Unknown" && s.CreatedAt > p.CreatedAt))
                .Select(p => (double?)p.Minutes).Min() ?? double.MaxValue).ThenBy(x => x.Name);
        }
        else if (latitude is double lat && longitude is double lon)
        {
            var scale = Math.Cos(lat * Math.PI / 180);
            ordered = q.OrderBy(x => (x.Latitude - lat) * (x.Latitude - lat) +
                Math.Min(Math.Abs(x.Longitude - lon), 360 - Math.Abs(x.Longitude - lon)) *
                Math.Min(Math.Abs(x.Longitude - lon), 360 - Math.Abs(x.Longitude - lon)) * scale * scale).ThenBy(x => x.Name);
        }
        else ordered = q.OrderBy(x => x.Name);
        var rows = await ordered.Skip((page - 1) * size).Take(size)
            .Select(x => new { x.Id, x.Name, x.Address, x.Category, x.Latitude, x.Longitude,
                areas = x.Areas.Select(a => new { a.Id, a.Name }).ToList() }).ToListAsync(ct);
        var results = new List<object>();
        foreach (var row in rows)
        {
            var statuses = new List<QueueResult>();
            foreach (var area in row.areas) statuses.Add(await queues.Read(area.Id, ct));
            results.Add(new { row.Id, row.Name, row.Address, row.Category, row.Latitude, row.Longitude, row.areas, statuses });
        }
        return Ok(new { total, page, size, items = results });
    }
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Detail(Guid id, CancellationToken ct)
    {
        var x = await db.Locations.AsNoTracking().Where(x => x.Id == id)
            .Select(x => new { x.Id, x.Name, x.Address, x.Category, x.Latitude, x.Longitude,
                areas = x.Areas.Select(a => new { a.Id, a.Name, a.AverageServiceMinutes, counters = a.Counters.Select(c => new { c.Id, c.Name, c.Active }) }).ToList() })
            .SingleOrDefaultAsync(ct);
        if (x is null) return NotFound();
        var statuses = new List<QueueResult>();
        foreach (var a in x.areas) statuses.Add(await queues.Read(a.Id, ct));
        return Ok(new { x.Id, x.Name, x.Address, x.Category, x.Latitude, x.Longitude, x.areas, statuses });
    }
    [HttpGet("areas/{id:guid}/history")]
    public async Task<IActionResult> History(Guid id, CancellationToken ct) => Ok(await db.QueueSnapshots.AsNoTracking()
        .Where(x => x.ServiceAreaId == id && x.Congestion != "Unknown" && x.ServiceArea.DeletedAt == null && x.ServiceArea.Location.DeletedAt == null).OrderByDescending(x => x.CreatedAt).Take(100)
        .Select(x => new { x.EstimatedCount, x.Confidence, x.Congestion, x.ObservedAt }).ToListAsync(ct));
    [Authorize, HttpPost("areas/{id:guid}/reports")]
    public async Task<IActionResult> Report(Guid id, ReportRequest request, CancellationToken ct)
    {
        if (!await db.ServiceAreas.AnyAsync(x => x.Id == id, ct)) return NotFound();
        var actor = User.UserId();
        var now = DateTimeOffset.UtcNow;
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var lockKey = BitConverter.ToInt64(System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(id + ":" + actor)), 0);
        await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({lockKey})", ct);
        if (await db.QueueObservations.AnyAsync(x => x.ServiceAreaId == id && x.ActorId == actor && x.Source == Source.Visitor && x.ObservedAt > now.AddMinutes(-5), ct))
            return StatusCode(429, new { error = "Wait five minutes before reporting this area again" });
        var obs = new QueueObservation { ServiceAreaId = id, Source = Source.Visitor, Count = request.Count, ActorId = actor, ObservedAt = now, Quality = .8 };
        db.QueueObservations.Add(obs);
        db.VisitorReports.Add(new VisitorReport { ObservationId = obs.Id, WaitMinutes = request.WaitMinutes });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Ok(await publisher.Refresh(id, ct));
    }
    [Authorize(Roles = "Staff,Administrator"), HttpPost("areas/{id:guid}/staff")]
    public async Task<IActionResult> Staff(Guid id, StaffRequest request, CancellationToken ct)
    {
        if (!await Access.CanManageArea(db, User, id, ct)) return Forbid();
        var obs = new QueueObservation { ServiceAreaId = id, Source = Source.Staff, Count = request.Count, ActorId = User.UserId(), ObservedAt = DateTimeOffset.UtcNow };
        db.QueueObservations.Add(obs); db.StaffUpdates.Add(new StaffUpdate { ObservationId = obs.Id });
        await db.SaveChangesAsync(ct);
        return Ok(await publisher.Refresh(id, ct));
    }
}
public static class Access
{
    public static async Task<bool> CanManageArea(QueueDb db, System.Security.Claims.ClaimsPrincipal user, Guid id, CancellationToken ct)
    {
        var org = user.Organization();
        if (org is null) return false;
        var location = await db.ServiceAreas.Where(a => a.Id == id && a.Location.OrganizationId == org)
            .Select(a => (Guid?)a.LocationId).SingleOrDefaultAsync(ct);
        return location.HasValue && (user.IsInRole("Administrator") ||
            user.IsInRole("Staff") && await db.UserLocations.AnyAsync(x => x.UserId == user.UserId() && x.LocationId == location && x.Assigned, ct));
    }
}
