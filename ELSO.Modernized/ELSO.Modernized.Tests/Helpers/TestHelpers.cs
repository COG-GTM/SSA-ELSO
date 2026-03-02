using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using ELSO.Modernized.Data;
using ELSO.Modernized.Model;

namespace ELSO.Modernized.Tests.Helpers
{
    public static class TestHelpers
    {
        public static ELSODbContext CreateInMemoryContext(string? dbName = null)
        {
            var options = new DbContextOptionsBuilder<ELSODbContext>()
                .UseInMemoryDatabase(databaseName: dbName ?? Guid.NewGuid().ToString())
                .Options;

            return new ELSODbContext(options);
        }

        public static void SeedFullEvent(ELSODbContext context, int eventId = 1, int personId = 1, int maxCount = 10)
        {
            var role = new Role
            {
                Code = "PART",
                Description = "Participant",
                CreatedDate = DateTime.Now
            };

            var mdrtRole = new Role
            {
                Code = "MDRT",
                Description = "Moderator",
                CreatedDate = DateTime.Now
            };

            var person = new Person
            {
                Id = personId,
                FirstName = "Test",
                LastName = "User",
                Email = "test@ssa.gov",
                Organization = "SSA",
                SSA_PIN = "123456",
                CreatedDate = DateTime.Now
            };

            var patternType = new PatternType
            {
                Id = 1,
                PatternDescp = "Daily",
                CreatedDate = DateTime.Now
            };

            var evnt = new Event
            {
                Id = eventId,
                EventName = "Test Event",
                ETypeCode = "MTMG",
                CreatedDate = DateTime.Now
            };

            var eventMaxCount = new EventMaxCount
            {
                RoleCode = "PART",
                EventId = eventId,
                eventMaxCount = maxCount,
                CreatedDate = DateTime.Now
            };

            var pattern = new Pattern
            {
                Id = eventId * 100,
                EventId = eventId,
                StartDate = DateTime.Now,
                EndDate = DateTime.Now.AddHours(2),
                PatternCount = 1,
                PatternStartCount = 1,
                PatternTypeId = 1,
                CreatedDate = DateTime.Now
            };

            var session = new Session
            {
                SessionId = eventId * 100,
                PatternId = eventId * 100,
                StartDate = DateTime.Now,
                EndDate = DateTime.Now.AddHours(2),
                OriginalStartDate = DateTime.Now,
                Location = "Room 101",
                CreatedDate = DateTime.Now
            };

            if (!context.Roles.Any(r => r.Code == "PART"))
                context.Roles.Add(role);
            if (!context.Roles.Any(r => r.Code == "MDRT"))
                context.Roles.Add(mdrtRole);
            context.Persons.Add(person);
            if (!context.PatternTypes.Any(pt => pt.Id == 1))
                context.PatternTypes.Add(patternType);
            context.Events.Add(evnt);
            context.EventMaxCounts.Add(eventMaxCount);
            context.Patterns.Add(pattern);
            context.Sessions.Add(session);
            context.SaveChanges();
        }

        public static Person AddPerson(ELSODbContext context, int personId, string pin)
        {
            var person = new Person
            {
                Id = personId,
                FirstName = "User",
                LastName = $"Person{personId}",
                Email = $"user{personId}@ssa.gov",
                Organization = "SSA",
                SSA_PIN = pin,
                CreatedDate = DateTime.Now
            };
            context.Persons.Add(person);
            context.SaveChanges();
            return person;
        }
    }
}
