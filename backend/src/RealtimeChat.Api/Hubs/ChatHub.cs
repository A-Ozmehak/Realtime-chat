using Microsoft.AspNetCore.SignalR;
using RealtimeChat.Api.Models;

namespace RealtimeChat.Api.Hubs;

public class ChatHub : Hub
{
    public async Task SendMessage(string userName, string text)
    {
        await Clients.All.SendAsync("ReceiveMessage", new
        {
            userName, text, sentAt = DateTime.Now
        });
    }
}