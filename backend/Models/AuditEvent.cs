namespace IrajeGuard;

public class AuditEvent
{
    public long Id { get; set; }

    public int ActorId { get; set; }

    public string Action { get; set; } = "";

    public int SessionId { get; set; }

    public DateTime CreatedAt { get; set; }
}