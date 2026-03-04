using Microsoft.EntityFrameworkCore;
using EventService.Model;

namespace EventService.Data;

public class EventServiceDbContext : DbContext
{
    public EventServiceDbContext(DbContextOptions<EventServiceDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Event> Event { get; set; } = null!;
    public virtual DbSet<EventMaxCount> EventMaxCount { get; set; } = null!;
    public virtual DbSet<EventType> EventType { get; set; } = null!;
    public virtual DbSet<Registration> Registration { get; set; } = null!;
    public virtual DbSet<Person> Person { get; set; } = null!;
    public virtual DbSet<PersonRole> PersonRole { get; set; } = null!;
    public virtual DbSet<Role> Role { get; set; } = null!;
    public virtual DbSet<Attendance> Attendance { get; set; } = null!;
    public virtual DbSet<Pattern> Pattern { get; set; } = null!;
    public virtual DbSet<Session> Session { get; set; } = null!;
    public virtual DbSet<PatternType> PatternType { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // EventMaxCount has composite key
        modelBuilder.Entity<EventMaxCount>()
            .HasKey(e => new { e.RoleCode, e.EventId });

        // Event relationships
        modelBuilder.Entity<Event>()
            .HasMany(e => e.EventMaxCount)
            .WithOne(e => e.Event)
            .HasForeignKey(e => e.EventId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Event>()
            .HasMany(e => e.Patterns)
            .WithOne(e => e.Event)
            .HasForeignKey(e => e.EventId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Event>()
            .HasMany(e => e.Registrations)
            .WithOne(e => e.Event)
            .HasForeignKey(e => e.EventId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Event>()
            .HasOne(e => e.EventType)
            .WithMany(et => et.Events)
            .HasForeignKey(e => e.ETypeCode)
            .OnDelete(DeleteBehavior.Restrict);

        // Person relationships
        modelBuilder.Entity<Person>()
            .HasMany(e => e.Registrations)
            .WithOne(e => e.Person)
            .HasForeignKey(e => e.PersonId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Person>()
            .HasMany(e => e.PersonRoles)
            .WithOne(e => e.Person)
            .HasForeignKey(e => e.PersonId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Person>()
            .HasMany(e => e.Attendances)
            .WithOne(e => e.Person)
            .HasForeignKey(e => e.PersonId)
            .OnDelete(DeleteBehavior.Restrict);

        // Role relationships
        modelBuilder.Entity<Role>()
            .HasMany(e => e.RoleEventCount)
            .WithOne(e => e.Role)
            .HasForeignKey(e => e.RoleCode)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Role>()
            .HasMany(e => e.Attendances)
            .WithOne(e => e.Role)
            .HasForeignKey(e => e.RoleCode)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Role>()
            .HasMany(e => e.Registrations)
            .WithOne(e => e.Role)
            .HasForeignKey(e => e.RoleCode)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Role>()
            .HasMany(e => e.PersonRoles)
            .WithOne(e => e.Role)
            .HasForeignKey(e => e.RoleCode)
            .OnDelete(DeleteBehavior.Restrict);

        // Pattern relationships
        modelBuilder.Entity<Pattern>()
            .HasMany(e => e.Sessions)
            .WithOne(e => e.Pattern)
            .HasForeignKey(e => e.PatternId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<PatternType>()
            .HasMany(e => e.Patterns)
            .WithOne(e => e.PatternType)
            .HasForeignKey(e => e.PatternTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        // Session relationships
        modelBuilder.Entity<Session>()
            .HasMany(e => e.Attendances)
            .WithOne(e => e.Session)
            .HasForeignKey(e => e.SessionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
