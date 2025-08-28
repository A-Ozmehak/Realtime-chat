using System.ComponentModel.DataAnnotations;

namespace RealtimeChat.Api.Models;

public class User
{
    public int Id { get; set; }
    
    [Required, MaxLength(32)]
    public string Username { get; set; } = "";
    
    [MaxLength(256)]
    public string? PasswordHash { get; set; }
    
    [MaxLength(256)]
    public string? DisplayName { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? LastSeenAt { get; set; }
    
    public ICollection<Message> Messages { get; set; } = new List<Message>();
}