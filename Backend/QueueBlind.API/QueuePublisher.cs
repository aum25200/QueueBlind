using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using QueueBlind.Infrastructure;

namespace QueueBlind.API;
public class QueuePublisher(QueueDb db, QueueService queues, IHubContext<QueueHub> hub)
{
    public async Task<QueueResult> Refresh(Guid areaId, CancellationToken ct)
    {
        var result = await queues.Refresh(areaId, ct);
        var location = await db.ServiceAreas.Where(x => x.Id == areaId).Select(x => x.LocationId).SingleAsync(ct);
        var clients = hub.Clients.Groups($"area:{areaId}", $"location:{location}");
        await clients.SendAsync("QueueUpdated", result, ct);
        await clients.SendAsync("WaitTimeChanged", result, ct);
        await clients.SendAsync("LocationStatusChanged", new { locationId = location, areaId, result.Status }, ct);
        if (result.Status == "High") await clients.SendAsync("QueueAlert", result, ct);
        return result;
    }
}
