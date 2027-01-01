using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using QueueBlind.Infrastructure;
using QueueBlind.Domain;

namespace QueueBlind.API;

public class QueueWorker(IServiceScopeFactory scopes, IHubContext<QueueHub> hub, ILogger<QueueWorker> log,
    IConfiguration config) : BackgroundService
{
    private readonly Dictionary<Guid, string> previous = new();
    private readonly Dictionary<Guid, bool> deviceHealth = new();
    private DateTimeOffset nextCleanup = DateTimeOffset.MinValue;
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(30));
        do
        {
            try
            {
                using var scope = scopes.CreateScope();
                var db = scope.ServiceProvider.GetRequiredService<QueueDb>();
                var service = scope.ServiceProvider.GetRequiredService<QueueService>();
                var areas = await db.ServiceAreas.AsNoTracking().Select(x => new { x.Id, x.LocationId }).ToListAsync(stoppingToken);
                foreach (var area in areas)
                {
                    var result = await service.Refresh(area.Id, stoppingToken);
                    await ProcessAlerts(db, result, stoppingToken);
                    var fingerprint = System.Text.Json.JsonSerializer.Serialize(result);
                    if (previous.GetValueOrDefault(area.Id) == fingerprint) continue;
                    previous[area.Id] = fingerprint;
                    var clients = hub.Clients.Groups($"area:{area.Id}", $"location:{area.LocationId}");
                    await clients.SendAsync("QueueUpdated", result, stoppingToken);
                    await clients.SendAsync("WaitTimeChanged", result, stoppingToken);
                    await clients.SendAsync("LocationStatusChanged", new { area.LocationId, area.Id, result.Status }, stoppingToken);
                    if (result.Status == "High") await clients.SendAsync("QueueAlert", result, stoppingToken);
                }
                var cutoff = DateTimeOffset.UtcNow.AddMinutes(-5);
                var devices = await db.CameraDevices.AsNoTracking().Select(x => new { x.Id, x.LastSeenAt }).ToListAsync(stoppingToken);
                foreach (var device in devices)
                {
                    var online = device.LastSeenAt > cutoff;
                    if (deviceHealth.TryGetValue(device.Id, out var wasOnline) && online != wasOnline)
                        log.LogInformation("Camera {DeviceId} health changed to {Online}", device.Id, online);
                    deviceHealth[device.Id] = online;
                }
                var retention = config.GetValue<int>("Retention:Days");
                if (retention >= 30 && DateTimeOffset.UtcNow >= nextCleanup)
                {
                    await using var tx = await db.Database.BeginTransactionAsync(stoppingToken);
                    await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({-728441L})", stoppingToken);
                    var cutoffTime = DateTimeOffset.UtcNow.AddDays(-retention);
                    await db.QueueObservations.IgnoreQueryFilters().Where(x => x.ObservedAt < cutoffTime)
                        .OrderBy(x => x.ObservedAt).Take(1000).ExecuteDeleteAsync(stoppingToken);
                    await tx.CommitAsync(stoppingToken);
                    nextCleanup = DateTimeOffset.UtcNow.AddDays(1);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception ex) { log.LogError(ex, "Queue refresh failed"); }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }
    private static async Task ProcessAlerts(QueueDb db, QueueResult result, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        var key = BitConverter.ToInt64(result.AreaId.ToByteArray(), 0);
        await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({key})", ct);
        var subscriptions = await db.QueueSubscriptions.Where(x => x.ServiceAreaId == result.AreaId).ToListAsync(ct);
        foreach (var sub in subscriptions)
        {
            var triggered = result.Count.HasValue && result.Count.Value >= sub.Threshold;
            if (triggered && !sub.Triggered)
                db.Notifications.Add(new Notification { UserId = sub.UserId, Message = $"Queue alert: {result.Count:F0} people are waiting in your followed service area." });
            sub.Triggered = triggered;
        }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }
}
