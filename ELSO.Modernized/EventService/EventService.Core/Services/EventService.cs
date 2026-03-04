using EventService.Data.Repositories;
using EventService.Model;
using Microsoft.Extensions.Logging;

namespace EventService.Core.Services;

public class EventServiceImpl : IEventService
{
    private readonly IUnitOfWork _uow;
    private readonly ILogger<EventServiceImpl> _logger;

    public EventServiceImpl(IUnitOfWork uow, ILogger<EventServiceImpl> logger)
    {
        _uow = uow;
        _logger = logger;
    }

    public IEnumerable<Event> GetEventByDate(DateTime date)
    {
        _logger.LogInformation("Retrieving events for date {Date}", date.ToString("yyyy-MM-dd"));
        return _uow.EventRepository.GetEventByDate(date);
    }

    public IEnumerable<Event> GetEventByPerson(int uid)
    {
        _logger.LogInformation("Retrieving events for person {PersonId}", uid);
        return _uow.EventRepository.GetByAttendee(uid);
    }

    public void Save(Event evnt)
    {
        if (evnt.Id > 0)
        {
            _logger.LogInformation("Updating event {EventId}", evnt.Id);
            _uow.EventRepository.Update(evnt);
        }
        else
        {
            _logger.LogInformation("Creating new event: {EventName}", evnt.EventName);
            _uow.EventRepository.Insert(evnt);
        }
        _uow.Save();
    }

    public IEnumerable<Event> UpcomingMeetings()
    {
        _logger.LogInformation("Retrieving upcoming meetings");
        return _uow.EventRepository.GetUpcomingMeetings();
    }

    /// <summary>
    /// Returns every record from database
    /// </summary>
    public IEnumerable<Event> GetAll()
    {
        _logger.LogInformation("Retrieving all events");
        return _uow.EventRepository.GetAllEvents();
    }

    /// <summary>
    /// Return an event by the UID
    /// </summary>
    public Event? GetEventByUID(int uid)
    {
        _logger.LogInformation("Retrieving event {EventId}", uid);
        return _uow.EventRepository.GetEventById(uid);
    }

    /// <summary>
    /// Returns past events
    /// </summary>
    public IEnumerable<Event> GetPastEvents()
    {
        _logger.LogInformation("Retrieving past events");
        return _uow.EventRepository.GetPastMeetings();
    }

    public IEnumerable<Person> GetAttendees(int uid)
    {
        _logger.LogInformation("Retrieving attendees for event {EventId}", uid);
        return _uow.EventRepository.GetAttendees(uid);
    }

    public IEnumerable<Person> GetAllAttendees(int uid)
    {
        _logger.LogInformation("Retrieving all attendees for event {EventId}", uid);
        return _uow.EventRepository.GetAllAttendees(uid);
    }

    public IEnumerable<Person> GetRegisterees(int uid)
    {
        _logger.LogInformation("Retrieving registerees for event {EventId}", uid);
        return _uow.EventRepository.GetRegisterees(uid);
    }

    public IEnumerable<Person> GetAllRegisterees(int uid)
    {
        _logger.LogInformation("Retrieving all registerees for event {EventId}", uid);
        return _uow.EventRepository.GetAllRegisterees(uid);
    }

    public bool SignIn(int eventId, int personId)
    {
        _logger.LogInformation("Sign-in attempt for event {EventId}, person {PersonId}", eventId, personId);
        var result = _uow.EventRepository.SignIn(eventId, personId);
        _logger.LogInformation("Sign-in result for event {EventId}, person {PersonId}: {Result}", eventId, personId, result);
        return result;
    }

    public bool IsSignedIn(int eventId, int personId)
    {
        return _uow.EventRepository.IsSignedIn(eventId, personId);
    }

    public bool IsRegister(int eventId, int personId)
    {
        return _uow.EventRepository.IsRegister(eventId, personId);
    }

    public string Register(int eventId, int personId, bool IsOrganizer)
    {
        _logger.LogInformation("Registration attempt for event {EventId}, person {PersonId}, isOrganizer: {IsOrganizer}",
            eventId, personId, IsOrganizer);
        var result = _uow.EventRepository.Register(eventId, personId, IsOrganizer);
        if (string.IsNullOrEmpty(result))
        {
            _logger.LogInformation("Registration successful for event {EventId}, person {PersonId}", eventId, personId);
        }
        else
        {
            _logger.LogWarning("Registration failed for event {EventId}, person {PersonId}: {Reason}", eventId, personId, result);
        }
        return result;
    }

    public string Unregister(int eventId, int personId)
    {
        _logger.LogInformation("Unregister attempt for event {EventId}, person {PersonId}", eventId, personId);
        return _uow.EventRepository.Unregister(eventId, personId);
    }

    public string registrationCount(int eventId)
    {
        return _uow.EventRepository.registrationCount(eventId);
    }

    public string deleteEvent(int eventId)
    {
        _logger.LogInformation("Delete event attempt for event {EventId}", eventId);
        var result = _uow.EventRepository.deleteEvent(eventId);
        _logger.LogInformation("Delete event result for event {EventId}: {Result}", eventId, result);
        return result;
    }
}
