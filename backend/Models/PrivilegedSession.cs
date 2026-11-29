namespace IrajeGuard;

public class PrivilegedSession
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public string Target { get; set; } = "";

    public string Reason { get; set; } = "";

    public DateTime StartedAt { get; set; }

    public DateTime ExpiresAt { get; set; }

    public string Status { get; set; } = "Active";

    public int Risk { get; set; }
}