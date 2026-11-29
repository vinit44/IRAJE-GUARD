namespace IrajeGuard;

public class CommandLog
{
    public int Id { get; set; }

    public int SessionId { get; set; }

    public int ActorId { get; set; }

    public string Command { get; set; } = "";

    public int Risk { get; set; }

    public string Explanation { get; set; } = "";

    public DateTime CreatedAt { get; set; }
}