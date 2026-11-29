using Microsoft.EntityFrameworkCore;

namespace IrajeGuard;

public class PamDbContext : DbContext
{
    public PamDbContext(
        DbContextOptions<PamDbContext> options
    ) : base(options)
    {
    }

    public DbSet<AdUser> Users => Set<AdUser>();

    public DbSet<PrivilegedSession> Sessions
        => Set<PrivilegedSession>();

    public DbSet<CommandLog> Commands
        => Set<CommandLog>();

    public DbSet<AuditEvent> Audit
        => Set<AuditEvent>();

    protected override void OnModelCreating(
        ModelBuilder modelBuilder
    )
    {
        base.OnModelCreating(modelBuilder);

        // Map user model to MySQL table
        modelBuilder.Entity<AdUser>()
            .ToTable("ad_users");

        // Username must be unique
        modelBuilder.Entity<AdUser>()
            .HasIndex(u => u.Username)
            .IsUnique();

        modelBuilder.Entity<AdUser>()
            .Property(u => u.Username)
            .HasMaxLength(100);

        // Privileged session relationship
        modelBuilder.Entity<PrivilegedSession>()
            .ToTable("privileged_sessions")
            .HasOne<AdUser>()
            .WithMany()
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Command log relationship with session
        modelBuilder.Entity<CommandLog>()
            .ToTable("session_command_logs")
            .HasOne<PrivilegedSession>()
            .WithMany()
            .HasForeignKey(c => c.SessionId)
            .OnDelete(DeleteBehavior.Restrict);

        // Command log relationship with user
        modelBuilder.Entity<CommandLog>()
            .HasOne<AdUser>()
            .WithMany()
            .HasForeignKey(c => c.ActorId)
            .OnDelete(DeleteBehavior.Restrict);

        // Audit table
        modelBuilder.Entity<AuditEvent>()
            .ToTable("audit_events");
    }
}