using Microsoft.EntityFrameworkCore;
using ELSO.Modernized.Model;

namespace ELSO.Modernized.Data
{
    public class ELSODbContext : DbContext
    {
        public ELSODbContext(DbContextOptions<ELSODbContext> options) : base(options) { }

        public virtual DbSet<Event> Events { get; set; } = null!;
        public virtual DbSet<Person> Persons { get; set; } = null!;
        public virtual DbSet<Pattern> Patterns { get; set; } = null!;
        public virtual DbSet<Session> Sessions { get; set; } = null!;
        public virtual DbSet<Attendance> Attendances { get; set; } = null!;
        public virtual DbSet<Registration> Registrations { get; set; } = null!;
        public virtual DbSet<Role> Roles { get; set; } = null!;
        public virtual DbSet<EventMaxCount> EventMaxCounts { get; set; } = null!;
        public virtual DbSet<EventType> EventTypes { get; set; } = null!;
        public virtual DbSet<PatternType> PatternTypes { get; set; } = null!;
        public virtual DbSet<PersonRole> PersonRoles { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // EventMaxCount composite key
            modelBuilder.Entity<EventMaxCount>()
                .HasKey(e => new { e.RoleCode, e.EventId });

            // Event property configurations
            modelBuilder.Entity<Event>()
                .Property(e => e.EventName)
                .IsUnicode(false);

            modelBuilder.Entity<Event>()
                .Property(e => e.ETypeCode)
                .IsFixedLength()
                .IsUnicode(false);

            modelBuilder.Entity<Event>()
                .Property(e => e.EventDescription)
                .IsUnicode(false);

            modelBuilder.Entity<Event>()
                .HasMany(e => e.EventMaxCount)
                .WithOne(e => e.Event)
                .HasForeignKey(e => e.EventId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Event>()
                .HasMany(e => e.Patterns)
                .WithOne(e => e.Event)
                .HasForeignKey(e => e.EventId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);

            // EventMaxCount property configurations
            modelBuilder.Entity<EventMaxCount>()
                .Property(e => e.RoleCode)
                .IsFixedLength()
                .IsUnicode(false);

            // EventType property configurations
            modelBuilder.Entity<EventType>()
                .Property(e => e.ETypeCode)
                .IsFixedLength()
                .IsUnicode(false);

            modelBuilder.Entity<EventType>()
                .Property(e => e.EventDescp)
                .IsUnicode(false);

            // Registration property configurations
            modelBuilder.Entity<Registration>()
                .Property(e => e.RoleCode)
                .IsFixedLength()
                .IsUnicode(false);

            // Person property configurations
            modelBuilder.Entity<Person>()
                .Property(e => e.Organization)
                .IsUnicode(false);

            modelBuilder.Entity<Person>()
                .Property(e => e.FirstName)
                .IsUnicode(false);

            modelBuilder.Entity<Person>()
                .Property(e => e.LastName)
                .IsUnicode(false);

            modelBuilder.Entity<Person>()
                .Property(e => e.Email)
                .IsUnicode(false);

            modelBuilder.Entity<Person>()
                .Property(e => e.Phone)
                .IsUnicode(false);

            modelBuilder.Entity<Person>()
                .Property(e => e.SSA_PIN)
                .IsFixedLength()
                .IsUnicode(false);

            modelBuilder.Entity<Person>()
                .HasMany(e => e.Registrations)
                .WithOne(e => e.Person)
                .HasForeignKey(e => e.PersonId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Person>()
                .HasMany(e => e.PersonRoles)
                .WithOne(e => e.Person)
                .HasForeignKey(e => e.PersonId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Person>()
                .HasMany(e => e.Attendances)
                .WithOne(e => e.Person)
                .HasForeignKey(e => e.PersonId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);

            // PersonRole property configurations
            modelBuilder.Entity<PersonRole>()
                .Property(e => e.RoleCode)
                .IsFixedLength()
                .IsUnicode(false);

            // Role property configurations
            modelBuilder.Entity<Role>()
                .Property(e => e.Code)
                .IsFixedLength()
                .IsUnicode(false);

            modelBuilder.Entity<Role>()
                .Property(e => e.Description)
                .IsUnicode(false);

            modelBuilder.Entity<Role>()
                .HasMany(e => e.RoleEventCount)
                .WithOne(e => e.Role)
                .HasForeignKey(e => e.RoleCode)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Role>()
                .HasMany(e => e.Attendances)
                .WithOne(e => e.Role)
                .HasForeignKey(e => e.RoleCode)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);

            // Attendance property configurations
            modelBuilder.Entity<Attendance>()
                .Property(e => e.RoleCode)
                .IsFixedLength()
                .IsUnicode(false);

            // Pattern relationships
            modelBuilder.Entity<Pattern>()
                .HasMany(e => e.Sessions)
                .WithOne(e => e.Pattern)
                .HasForeignKey(e => e.PatternId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);

            // Session property configurations
            modelBuilder.Entity<Session>()
                .Property(e => e.Location)
                .IsUnicode(false);

            modelBuilder.Entity<Session>()
                .HasMany(e => e.Attendances)
                .WithOne(e => e.Session)
                .HasForeignKey(e => e.SessionId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);

            // PatternType property configurations
            modelBuilder.Entity<PatternType>()
                .Property(e => e.PatternDescp)
                .IsUnicode(false);

            modelBuilder.Entity<PatternType>()
                .HasMany(e => e.Patterns)
                .WithOne(e => e.PatternType)
                .HasForeignKey(e => e.PatternTypeId)
                .IsRequired()
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
