using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using RealtimeChat.Api.Data;
using RealtimeChat.Api.Models;
using Microsoft.AspNetCore.SignalR;
using RealtimeChat.Api.Hubs;

namespace RealtimeChat.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class MessagesController: ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IHubContext<ChatHub> _hub;

    public MessagesController(AppDbContext db, IHubContext<ChatHub> hub)
    {
        _db = db;
        _hub = hub;
    }
    
    public record CreateMessageRequest(
        [property: Required, StringLength(32, MinimumLength = 3)] string Username,
        [property: Required, StringLength(2000, MinimumLength = 1)] string Text,
        int RoomId = 1
    );      
        
    public record MessageDto(int Id, string Username, string Text, DateTime SentAt,  int RoomId);
    
    // GET /api/messages?limit=50&roomId=1
    [HttpGet]
    public async Task<ActionResult<IEnumerable<MessageDto>>> Get([FromQuery] int limit = 50, [FromQuery] int? roomId = null, CancellationToken ct = default)
    {
        limit = Math.Clamp(limit, 1, 200);

        IQueryable<Message> query = _db.Messages;
        if (roomId.HasValue) query = query.Where(m => m.RoomId == roomId.Value);
        
        var items = await query
            .OrderByDescending(m => m.SentAt)
            .Take(limit)
            .Select(m => new MessageDto(m.Id, m.User.Username, m.Text, m.SentAt, m.RoomId))
            .ToListAsync(ct);
        return Ok(items);
    }
    
    // GET /api/messages/{id}
    [HttpGet("{id:int}")]
    public async Task<ActionResult<MessageDto>> GetById(int id, CancellationToken ct = default)
    {
        var dto = await _db.Messages
            .Where(m => m.Id == id)
            .Select(x => new MessageDto(x.Id, x.User.Username, x.Text, x.SentAt, x.RoomId))
            .FirstOrDefaultAsync(ct);
        
        return dto is null ? NotFound() : Ok(dto);
    }
    
    // POST /api/messages
    [HttpPost]
    public async Task<ActionResult<MessageDto>> Post([FromBody] CreateMessageRequest request,
        CancellationToken ct = default)
    {
        var user = await _db.Users.FirstOrDefaultAsync(u => u.Username == request.Username, ct);
        if (user == null)
        {
            user = new User { Username = request.Username, CreatedAt = DateTime.UtcNow };
            _db.Users.Add(user);
            await _db.SaveChangesAsync(ct);
        }

        var msg = new Message
        {
            UserId = user.Id,
            RoomId = request.RoomId,
            Text = request.Text.Trim(),
            SentAt = DateTime.UtcNow
        };
        
        _db.Messages.Add(msg);
        await _db.SaveChangesAsync(ct);
        
        var dto = new MessageDto(msg.Id, user.Username, msg.Text, msg.SentAt, msg.RoomId);
        
        // Broadcasta till SignalR-gruppen för rummet
        await _hub.Clients.Group($"room:{dto.RoomId}")
            .SendAsync("ReceiveMessage", new { id = dto.Id, username = dto.Username, text = dto.Text, sentAt = dto.SentAt, roomId = dto.RoomId }, ct);
        
        return CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto);
    }
}
