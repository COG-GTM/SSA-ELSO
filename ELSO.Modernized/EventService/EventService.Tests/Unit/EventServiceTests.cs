using Moq;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using EventService.Core.Services;
using EventService.Data.Repositories;
using EventService.Model;

namespace EventService.Tests.Unit;

/// <summary>
/// Unit tests for EventServiceImpl (business logic layer).
/// Uses Moq to isolate from data layer.
/// </summary>
public class EventServiceTests
{
    private readonly Mock<IUnitOfWork> _mockUow;
    private readonly Mock<IEventRepository> _mockEventRepo;
    private readonly Mock<ILogger<EventServiceImpl>> _mockLogger;
    private readonly EventServiceImpl _sut;

    public EventServiceTests()
    {
        _mockUow = new Mock<IUnitOfWork>();
        _mockEventRepo = new Mock<IEventRepository>();
        _mockLogger = new Mock<ILogger<EventServiceImpl>>();

        _mockUow.Setup(u => u.EventRepository).Returns(_mockEventRepo.Object);
        _sut = new EventServiceImpl(_mockUow.Object, _mockLogger.Object);
    }

    [Fact]
    public void GetAll_ReturnsAllEvents()
    {
        // Arrange
        var events = new List<Event>
        {
            new Event { Id = 1, EventName = "Event 1" },
            new Event { Id = 2, EventName = "Event 2" }
        };
        _mockEventRepo.Setup(r => r.GetAllEvents()).Returns(events);

        // Act
        var result = _sut.GetAll();

        // Assert
        result.Should().HaveCount(2);
        _mockEventRepo.Verify(r => r.GetAllEvents(), Times.Once);
    }

    [Fact]
    public void GetEventByUID_ReturnsEvent_WhenFound()
    {
        var evnt = new Event { Id = 1, EventName = "Test Event" };
        _mockEventRepo.Setup(r => r.GetEventById(1)).Returns(evnt);

        var result = _sut.GetEventByUID(1);

        result.Should().NotBeNull();
        result!.EventName.Should().Be("Test Event");
    }

    [Fact]
    public void GetEventByUID_ReturnsNull_WhenNotFound()
    {
        _mockEventRepo.Setup(r => r.GetEventById(999)).Returns((Event?)null);

        var result = _sut.GetEventByUID(999);

        result.Should().BeNull();
    }

    [Fact]
    public void GetPastEvents_ReturnsPastMeetings()
    {
        var past = new List<Event> { new Event { Id = 1, EventName = "Past" } };
        _mockEventRepo.Setup(r => r.GetPastMeetings()).Returns(past);

        var result = _sut.GetPastEvents();

        result.Should().HaveCount(1);
    }

    [Fact]
    public void UpcomingMeetings_ReturnsUpcomingEvents()
    {
        var upcoming = new List<Event> { new Event { Id = 1, EventName = "Upcoming" } };
        _mockEventRepo.Setup(r => r.GetUpcomingMeetings()).Returns(upcoming);

        var result = _sut.UpcomingMeetings();

        result.Should().HaveCount(1);
    }

    [Fact]
    public void GetEventByDate_ReturnsEventsForDate()
    {
        var date = new DateTime(2026, 3, 1);
        var events = new List<Event> { new Event { Id = 1, EventName = "March Event" } };
        _mockEventRepo.Setup(r => r.GetEventByDate(date)).Returns(events);

        var result = _sut.GetEventByDate(date);

        result.Should().HaveCount(1);
    }

    [Fact]
    public void Save_InsertsNewEvent_WhenIdIsZero()
    {
        var evnt = new Event { Id = 0, EventName = "New Event" };

        _sut.Save(evnt);

        _mockEventRepo.Verify(r => r.Insert(evnt), Times.Once);
        _mockUow.Verify(u => u.Save(), Times.Once);
    }

    [Fact]
    public void Save_UpdatesEvent_WhenIdIsPositive()
    {
        var evnt = new Event { Id = 5, EventName = "Existing Event" };

        _sut.Save(evnt);

        _mockEventRepo.Verify(r => r.Update(evnt), Times.Once);
        _mockUow.Verify(u => u.Save(), Times.Once);
    }

    [Fact]
    public void SignIn_DelegatesToRepository()
    {
        _mockEventRepo.Setup(r => r.SignIn(1, 2)).Returns(true);

        var result = _sut.SignIn(1, 2);

        result.Should().BeTrue();
        _mockEventRepo.Verify(r => r.SignIn(1, 2), Times.Once);
    }

    [Fact]
    public void IsSignedIn_DelegatesToRepository()
    {
        _mockEventRepo.Setup(r => r.IsSignedIn(1, 2)).Returns(true);

        var result = _sut.IsSignedIn(1, 2);

        result.Should().BeTrue();
    }

    [Fact]
    public void IsRegister_DelegatesToRepository()
    {
        _mockEventRepo.Setup(r => r.IsRegister(1, 2)).Returns(false);

        var result = _sut.IsRegister(1, 2);

        result.Should().BeFalse();
    }

    [Fact]
    public void Register_ReturnsEmptyString_OnSuccess()
    {
        _mockEventRepo.Setup(r => r.Register(1, 2, false)).Returns("");

        var result = _sut.Register(1, 2, false);

        result.Should().BeEmpty();
    }

    [Fact]
    public void Unregister_DelegatesToRepository()
    {
        _mockEventRepo.Setup(r => r.Unregister(1, 2)).Returns("");

        var result = _sut.Unregister(1, 2);

        result.Should().BeEmpty();
    }

    [Fact]
    public void deleteEvent_ReturnsSuccess_WhenEventDeleted()
    {
        _mockEventRepo.Setup(r => r.deleteEvent(1)).Returns("Success");

        var result = _sut.deleteEvent(1);

        result.Should().Be("Success");
    }
}
