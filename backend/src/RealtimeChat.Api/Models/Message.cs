using System.ComponentModel.DataAnnotations;

namespace RealtimeChat.Api.Models;

public class Message
{
    public int Id { get; set; }
    
    [Required]
    public int UserId { get; set; }
    
    public User User { get; set; } = null;
    
    [Required, MaxLength(2000)]
    public string Text { get; set; } = "";
    public DateTime SentAt { get; set; } = DateTime.UtcNow;
    
    [MaxLength(64)]
    public int RoomId { get; set; }
    
    public bool IsEdited { get; set; }
    
    public DateTime? EditedAt { get; set; }
}