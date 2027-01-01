using Microsoft.AspNetCore.SignalR;
namespace QueueBlind.API;

public class QueueHub : Hub
{
    public Task SubscribeLocation(Guid id) => Groups.AddToGroupAsync(Context.ConnectionId, $"location:{id}");
    public Task UnsubscribeLocation(Guid id) => Groups.RemoveFromGroupAsync(Context.ConnectionId, $"location:{id}");
    public Task SubscribeArea(Guid id) => Groups.AddToGroupAsync(Context.ConnectionId, $"area:{id}");
    public Task UnsubscribeArea(Guid id) => Groups.RemoveFromGroupAsync(Context.ConnectionId, $"area:{id}");
}
