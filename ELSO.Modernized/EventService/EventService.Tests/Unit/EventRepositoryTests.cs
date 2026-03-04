using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using EventService.Data;
using EventService.Data.Repositories;
using EventService.Model;
using EventService.Tests.Helpers;

namespace EventService.Tests.Unit;

/// <summary>
/// Unit tests for EventRepository using EF Core InMemory provider.
/// </summary>
public class EventRepositoryTests : IDisposable
{
    private readonly EventServiceDbContext _context;
    private readonly EventRepository _repo;

    public EventRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<EventServiceDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new EventServiceDbContext(options);
        TestDataSeeder.Seed(_context);
        _repo = new EventRepository(_context);
    }

    public void Dispose()
    {
        _context.Dispose();
    }

    [Fact]
    public void GetAllEvents_ReturnsAllEvents()
    {
        var events = _repo.GetAllEvents();
        events.Should().NotBeEmpty();
    }

    [Fact]
    public void GetEventById_ReturnsEvent_WhenExists()
    {
        var evnt = _repo.GetEventById(1);
        evnt.Should().NotBeNull();
        evnt!.EventName.Should().Be("Upcoming Team Meeting");
    }

    [Fact]
    public void GetEventById_ReturnsNull_WhenNotExists()
    {
        var evnt = _repo.GetEventById(999);
        evnt.Should().BeNull();
    }

    [Fact]
    public void GetUpcomingMeetings_ReturnsUpcomingEvents()
    {
        var upcoming = _repo.GetUpcomingMeetings();
        upcoming.Should().NotBeEmpty();
        upcoming.Should().Contain(e => e.EventName == "Upcoming Team Meeting");
    }

    [Fact]
    public void GetPastMeetings_ReturnsPastEvents()
    {
        var past = _repo.GetPastMeetings();
        past.Should().NotBeEmpty();
        past.Should().Contain(e => e.EventName == "Past Training Session");
    }

    [Fact]
    public void GetEventByDate_ReturnsEvents_WhenDateMatches()
    {
        var events = _repo.GetEventByDate(DateTime.Now.AddDays(-1));
        events.Should().NotBeEmpty();
    }

    [Fact]
    public void GetEventByDate_ReturnsEmpty_WhenNoMatch()
    {
        var events = _repo.GetEventByDate(DateTime.Now.AddDays(100));
        events.Should().BeEmpty();
    }

    [Fact]
    public void GetAttendees_ReturnsParticipants()
    {
        var attendees = _repo.GetAttendees(1);
        attendees.Should().NotBeEmpty();
        attendees.Should().Contain(p => p.FirstName == "Jane");
    }

    [Fact]
    public void GetAllAttendees_ReturnsAllRoles()
    {
        var attendees = _repo.GetAllAttendees(1);
        attendees.Should().NotBeEmpty();
        attendees.Count().Should().BeGreaterThanOrEqualTo(2);
    }

    [Fact]
    public void GetRegisterees_ReturnsRegisteredParticipants()
    {
        var registerees = _repo.GetRegisterees(1);
        registerees.Should().NotBeEmpty();
    }

    [Fact]
    public void GetAllRegisterees_ReturnsAllRegistrants()
    {
        var registerees = _repo.GetAllRegisterees(1);
        registerees.Should().NotBeEmpty();
    }

    [Fact]
    public void GetOrganizers_ReturnsModerators()
    {
        var organizers = _repo.GetOrganizers(1);
        organizers.Should().NotBeEmpty();
        organizers.Should().Contain(p => p.FirstName == "John");
    }

    [Fact]
    public void IsSignedIn_ReturnsTrue_WhenPersonAttended()
    {
        var result = _repo.IsSignedIn(1, 2);
        result.Should().BeTrue();
    }

    [Fact]
    public void IsSignedIn_ReturnsFalse_WhenPersonNotAttended()
    {
        var result = _repo.IsSignedIn(1, 3);
        result.Should().BeFalse();
    }

    [Fact]
    public void IsRegister_ReturnsTrue_WhenPersonRegistered()
    {
        var result = _repo.IsRegister(1, 2);
        result.Should().BeTrue();
    }

    [Fact]
    public void IsRegister_ReturnsFalse_WhenPersonNotRegistered()
    {
        var result = _repo.IsRegister(1, 3);
        result.Should().BeFalse();
    }

    [Fact]
    public void SignIn_ReturnsTrue_WhenSuccessful()
    {
        var result = _repo.SignIn(1, 3);
        result.Should().BeTrue();

        // Verify attendance was created
        var isSignedIn = _repo.IsSignedIn(1, 3);
        isSignedIn.Should().BeTrue();
    }

    [Fact]
    public void SignIn_ReturnsFalse_WhenEventNotFound()
    {
        var result = _repo.SignIn(999, 1);
        result.Should().BeFalse();
    }

    [Fact]
    public void Register_ReturnsEmpty_WhenSuccessful()
    {
        var result = _repo.Register(1, 3, false);
        result.Should().BeEmpty();

        // Verify registration
        var isRegistered = _repo.IsRegister(1, 3);
        isRegistered.Should().BeTrue();
    }

    [Fact]
    public void Register_ReturnsError_WhenEventNotFound()
    {
        var result = _repo.Register(999, 1, false);
        result.Should().NotBeEmpty();
    }

    [Fact]
    public void Unregister_ReturnsEmpty_WhenSuccessful()
    {
        // person2 is registered for event 1
        var result = _repo.Unregister(1, 2);
        result.Should().BeEmpty();

        // Verify unregistration
        var isRegistered = _repo.IsRegister(1, 2);
        isRegistered.Should().BeFalse();
    }

    [Fact]
    public void Unregister_ReturnsError_WhenNotRegistered()
    {
        var result = _repo.Unregister(1, 3);
        result.Should().NotBeEmpty();
    }

    [Fact]
    public void registrationCount_ReturnsEmpty_WhenNotFull()
    {
        var result = _repo.registrationCount(1);
        result.Should().BeEmpty();
    }

    [Fact]
    public void registrationCount_ReturnsError_WhenEventNotFound()
    {
        var result = _repo.registrationCount(999);
        result.Should().NotBeEmpty();
    }

    [Fact]
    public void deleteEvent_ReturnsSuccess_WhenEventExists()
    {
        var result = _repo.deleteEvent(1);
        result.Should().Be("Success");

        // Verify event was deleted
        var evnt = _repo.GetEventById(1);
        evnt.Should().BeNull();
    }

    [Fact]
    public void deleteEvent_ReturnsError_WhenEventNotExists()
    {
        var result = _repo.deleteEvent(999);
        result.Should().Be("Event cannot be deleted");
    }

    [Fact]
    public void GetByAttendee_ReturnsEmptyList()
    {
        // GetByAttendee returns empty list in current implementation
        var events = _repo.GetByAttendee(1);
        events.Should().NotBeNull();
    }

    [Fact]
    public void GetByOrganizers_ReturnsOrganizerEvents()
    {
        var events = _repo.GetByOrganizers(1);
        events.Should().NotBeEmpty();
    }

    [Fact]
    public void Insert_AddsNewEvent()
    {
        var newEvent = new Event
        {
            Id = 10,
            EventName = "New Test Event",
            CreatedDate = DateTime.Now,
            ModifiedDate = DateTime.Now
        };
        _repo.Insert(newEvent);
        _context.SaveChanges();

        var found = _context.Event.Find(10);
        found.Should().NotBeNull();
        found!.EventName.Should().Be("New Test Event");
    }
}
