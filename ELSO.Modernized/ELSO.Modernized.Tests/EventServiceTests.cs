using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Xunit;
using ELSO.Modernized.Data;
using ELSO.Modernized.Data.Repositories;
using ELSO.Modernized.Model;
using ELSO.Modernized.Services;
using ELSO.Modernized.Tests.Helpers;

namespace ELSO.Modernized.Tests
{
    public class EventServiceTests
    {
        private (EventService service, ELSODbContext context) CreateService(string? dbName = null)
        {
            var context = TestHelpers.CreateInMemoryContext(dbName);
            var uow = new UnitOfWork(context);
            var service = new EventService(uow);
            return (service, context);
        }

        [Fact]
        public void GetAll_ReturnsEvents()
        {
            var (service, context) = CreateService();
            TestHelpers.SeedFullEvent(context, eventId: 1);
            TestHelpers.SeedFullEvent(context, eventId: 2, personId: 2);

            var results = service.GetAll().ToList();

            Assert.True(results.Count >= 2);
        }

        [Fact]
        public void GetEventByUID_ReturnsCorrectEvent()
        {
            var (service, context) = CreateService();
            TestHelpers.SeedFullEvent(context, eventId: 10);
            TestHelpers.SeedFullEvent(context, eventId: 20, personId: 2);

            var result = service.GetEventByUID(10);

            Assert.NotNull(result);
            Assert.Equal(10, result!.Id);
            Assert.Equal("Test Event", result.EventName);
        }

        [Fact]
        public void Save_InsertsNewEvent()
        {
            var (service, context) = CreateService();

            // Seed required references
                        context.PatternTypes.Add(new PatternType { Id = 1, PatternDescp = "Daily", CreatedDate = DateTime.Now });
                        context.Roles.Add(new Role { Code = "PART", Description = "Participant", CreatedDate = DateTime.Now });
            context.SaveChanges();

            var newEvent = new Event
            {
                EventName = "New Meeting",
                ETypeCode = "MTMG",
                CreatedDate = DateTime.Now,
                Patterns = new List<Pattern>
                {
                    new Pattern
                    {
                        StartDate = DateTime.Now,
                        EndDate = DateTime.Now.AddHours(1),
                        PatternCount = 1,
                        PatternStartCount = 1,
                        PatternTypeId = 1,
                        CreatedDate = DateTime.Now,
                        Sessions = new List<Session>
                        {
                            new Session
                            {
                                StartDate = DateTime.Now,
                                EndDate = DateTime.Now.AddHours(1),
                                OriginalStartDate = DateTime.Now,
                                Location = "Room 200",
                                CreatedDate = DateTime.Now
                            }
                        }
                    }
                }
            };

            service.Save(newEvent);

            var saved = context.Events.FirstOrDefault(e => e.EventName == "New Meeting");
            Assert.NotNull(saved);
        }

        [Fact]
        public void Save_UpdatesExistingEvent()
        {
            var (service, context) = CreateService();
            TestHelpers.SeedFullEvent(context, eventId: 1);

            var evnt = context.Events.Find(1);
            Assert.NotNull(evnt);
            evnt!.EventName = "Updated Event Name";
            service.Save(evnt);

            var updated = context.Events.Find(1);
            Assert.Equal("Updated Event Name", updated!.EventName);
        }

        [Fact]
        public void SignIn_CreatesAttendanceRecord()
        {
            var (service, context) = CreateService();
            TestHelpers.SeedFullEvent(context, eventId: 1, personId: 1);

            var result = service.SignIn(1, 1);

            Assert.True(result);
            var attendance = context.Attendances.FirstOrDefault(a => a.PersonId == 1);
            Assert.NotNull(attendance);
            Assert.Equal("PART", attendance!.RoleCode);
        }

        [Fact]
        public void IsSignedIn_ReturnsTrueAfterSignIn()
        {
            var (service, context) = CreateService();
            TestHelpers.SeedFullEvent(context, eventId: 1, personId: 1);

            service.SignIn(1, 1);
            var result = service.IsSignedIn(1, 1);

            Assert.True(result);
        }

        [Fact]
        public void SignIn_ReturnsFalseForNullEvent()
        {
            var (service, context) = CreateService();
            TestHelpers.SeedFullEvent(context, eventId: 1, personId: 1);

            var result = service.SignIn(999, 1);

            Assert.False(result);
        }

        [Fact]
        public void SignIn_ReturnsFalseForNullPerson()
        {
            var (service, context) = CreateService();
            TestHelpers.SeedFullEvent(context, eventId: 1, personId: 1);

            var result = service.SignIn(1, 999);

            Assert.False(result);
        }

        [Fact]
        public void Register_CreatesRegistrationRecord()
        {
            var (service, context) = CreateService();
            TestHelpers.SeedFullEvent(context, eventId: 1, personId: 1, maxCount: 10);

            var result = service.Register(1, 1, false);

            Assert.Equal("", result);
            var reg = context.Registrations.FirstOrDefault(r => r.PersonId == 1 && r.EventId == 1);
            Assert.NotNull(reg);
        }

        [Fact]
        public void Register_EnforcesMaxCountLimit()
        {
            var (service, context) = CreateService();
            TestHelpers.SeedFullEvent(context, eventId: 1, personId: 1, maxCount: 1);

            // First registration should succeed
            var person2 = TestHelpers.AddPerson(context, 2, "654321");
            var result1 = service.Register(1, 2, false);
            Assert.Equal("", result1);

            // Second registration should fail (max is 1)
            var person3 = TestHelpers.AddPerson(context, 3, "111111");
            var result2 = service.Register(1, 3, false);
            Assert.Equal("Registration maximum limit has been reached. Please contact meeting organizer", result2);
        }

        [Fact]
        public void IsRegister_DetectsDuplicateRegistration()
        {
            var (service, context) = CreateService();
            TestHelpers.SeedFullEvent(context, eventId: 1, personId: 1, maxCount: 10);

            service.Register(1, 1, false);
            var result = service.IsRegister(1, 1);

            Assert.True(result);
        }

        [Fact]
        public void Unregister_RemovesRegistration()
        {
            var (service, context) = CreateService();
            TestHelpers.SeedFullEvent(context, eventId: 1, personId: 1, maxCount: 10);

            service.Register(1, 1, false);
            Assert.True(service.IsRegister(1, 1));

            service.Unregister(1, 1);
            Assert.False(service.IsRegister(1, 1));
        }

        [Fact]
        public void deleteEvent_CascadeDeletes()
        {
            var (service, context) = CreateService();
            TestHelpers.SeedFullEvent(context, eventId: 1, personId: 1);

            // Add attendance and registration to ensure cascading works
            service.SignIn(1, 1);
            service.Register(1, 1, false);

            Assert.NotNull(context.Events.Find(1));

            var result = service.deleteEvent(1);

            Assert.Equal("Success", result);
            Assert.Null(context.Events.Find(1));
            Assert.Empty(context.Patterns.Where(p => p.EventId == 1));
            Assert.Empty(context.Registrations.Where(r => r.EventId == 1));
        }
    }
}
