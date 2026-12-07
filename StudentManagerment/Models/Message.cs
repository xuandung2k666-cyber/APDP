namespace StudentManagerment.Models;

public sealed class Message
{
    public int Id { get; set; }
    public int SenderUserId { get; set; }
    public int RecipientUserId { get; set; }
    public string Subject { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public DateTime SentAt { get; set; }
    public bool IsRead { get; set; }
}
