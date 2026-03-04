using EventService.Data;
using EventService.Model;

namespace EventService.Tests.Helpers;

/// <summary>
/// Seeds an in-memory EventServiceDbContext with realistic test data.
/// </summary>
public static class TestDataSeeder
{
    public static void Seed(EventServiceDbContext context)
    {
        // Roles
        var partRole = new Role
        {
            Code = "PART",
            Description = "Participant",
            IsEventRole = true,
            StartDate = new DateTime(2020, 1, 1),
            CreatedDate = DateTime.Now,
            ModifiedDate = DateTime.Now
        };
        var mdrtRole = new Role
        {
            Code = "MDRT",
            Description = "Moderator",
            IsEventRole = true,
            StartDate = new DateTime(2020, 1, 1),
            CreatedDate = DateTime.Now,
            ModifiedDate = DateTime.Now
        };
        context.Role.AddRange(partRole, mdrtRole);

        // Event Types
        var meetingType = new EventType
        {
            ETypeCode = "MEET",
            EventDescp = "Meeting",
            StartDate = new DateTime(2020, 1, 1),
            CreatedDate = DateTime.Now,
            ModifiedDate = DateTime.Now
        };
        context.EventType.Add(meetingType);

        // Pattern Type
        var weeklyType = new PatternType
        {
            Id = 1,
            PatternDescp = "Weekly",
            StartDate = new DateTime(2020, 1, 1),
            CreatedDate = DateTime.Now,
            ModifiedDate = DateTime.Now
        };
        context.PatternType.Add(weeklyType);

        // Persons
        var person1 = new Person
        {
            Id = 1,
            FirstName = "John",
            LastName = "Doe",
            Email = "john.doe@ssa.gov",
            Phone = "555-0101",
            Organization = "SSA",
            CreatedDate = DateTime.Now,
            ModifiedDate = DateTime.Now
        };
        var person2 = new Person
        {
            Id = 2,
            FirstName = "Jane",
            LastName = "Smith",
            Email = "jane.smith@ssa.gov",
            Phone = "555-0102",
            Organization = "SSA",
            CreatedDate = DateTime.Now,
            ModifiedDate = DateTime.Now
        };
        var person3 = new Person
        {
            Id = 3,
            FirstName = "Bob",
            LastName = "Wilson",
            Email = "bob.wilson@ssa.gov",
            Phone = "555-0103",
            Organization = "SSA",
            CreatedDate = DateTime.Now,
            ModifiedDate = DateTime.Now
        };
        context.Person.AddRange(person1, person2, person3);

        // Events
        var upcomingEvent = new Event
        {
            Id = 1,
            EventName = "Upcoming Team Meeting",
            ETypeCode = "MEET",
            CreatedDate = DateTime.Now,
            ModifiedDate = DateTime.Now
        };
        var pastEvent = new Event
        {
            Id = 2,
            EventName = "Past Training Session",
            ETypeCode = "MEET",
            CreatedDate = DateTime.Now,
            ModifiedDate = DateTime.Now
        };
        var futureEvent = new Event
        {
            Id = 3,
            EventName = "Future Workshop",
            ETypeCode = "MEET",
            CreatedDate = DateTime.Now,
            ModifiedDate = DateTime.Now
        };
        context.Event.AddRange(upcomingEvent, pastEvent, futureEvent);

        // EventMaxCount for event 1
        var maxCount = new EventMaxCount
        {
            EventId = 1,
            RoleCode = "PART",
            eventMaxCount = 10,
            CreatedDate = DateTime.Now,
            ModifiedDate = DateTime.Now
        };
        context.EventMaxCount.Add(maxCount);

        // Patterns
        var upcomingPattern = new Pattern
        {
            Id = 1,
            EventId = 1,
            PatternTypeId = 1,
            StartDate = DateTime.Now.AddDays(-1),
            EndDate = DateTime.Now.AddDays(10),
            PatternCount = 1,
            PatternStartCount = 1,
            CreatedDate = DateTime.Now,
            ModifiedDate = DateTime.Now
        };
        var pastPattern = new Pattern
        {
            Id = 2,
            EventId = 2,
            PatternTypeId = 1,
            StartDate = DateTime.Now.AddDays(-30),
            EndDate = DateTime.Now.AddDays(-10),
            PatternCount = 1,
            PatternStartCount = 1,
            CreatedDate = DateTime.Now,
            ModifiedDate = DateTime.Now
        };
        var futurePattern = new Pattern
        {
            Id = 3,
            EventId = 3,
            PatternTypeId = 1,
            StartDate = DateTime.Now.AddDays(30),
            EndDate = DateTime.Now.AddDays(60),
            PatternCount = 1,
            PatternStartCount = 1,
            CreatedDate = DateTime.Now,
            ModifiedDate = DateTime.Now
        };
        context.Pattern.AddRange(upcomingPattern, pastPattern, futurePattern);

        // Sessions
        var session1 = new Session
        {
            SessionId = 1,
            PatternId = 1,
            PatternCycleId = 1,
            EventId = 1,
            OriginalStartDate = DateTime.Now.AddDays(-1),
            StartDate = DateTime.Now.AddDays(-1),
            EndDate = DateTime.Now.AddDays(10),
            Location = "Room 101",
            CreatedDate = DateTime.Now,
            ModifiedDate = DateTime.Now
        };
        var session2 = new Session
        {
            SessionId = 2,
            PatternId = 2,
            PatternCycleId = 1,
            EventId = 2,
            OriginalStartDate = DateTime.Now.AddDays(-30),
            StartDate = DateTime.Now.AddDays(-30),
            EndDate = DateTime.Now.AddDays(-10),
            Location = "Room 202",
            CreatedDate = DateTime.Now,
            ModifiedDate = DateTime.Now
        };
        context.Session.AddRange(session1, session2);

        // Attendance — person2 attended event 1 session
        var attendance1 = new Attendance
        {
            Id = 1,
            SessionId = 1,
            PersonId = 2,
            RoleCode = "PART",
            ParticipatedDate = DateTime.Now.AddDays(-1),
            CreatedDate = DateTime.Now,
            ModifiedDate = DateTime.Now
        };
        // person1 is moderator of event 1
        var attendance2 = new Attendance
        {
            Id = 2,
            SessionId = 1,
            PersonId = 1,
            RoleCode = "MDRT",
            ParticipatedDate = DateTime.Now.AddDays(-1),
            CreatedDate = DateTime.Now,
            ModifiedDate = DateTime.Now
        };
        context.Attendance.AddRange(attendance1, attendance2);

        // Registrations — person2 registered for event 1
        var registration1 = new Registration
        {
            Id = 1,
            EventId = 1,
            PersonId = 2,
            RoleCode = "PART",
            AssignmentDate = DateTime.Now.AddDays(-5),
            CreatedDate = DateTime.Now,
            ModifiedDate = DateTime.Now
        };
        context.Registration.Add(registration1);

        context.SaveChanges();
    }
}
