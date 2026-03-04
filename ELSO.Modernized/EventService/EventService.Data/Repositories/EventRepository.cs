using Microsoft.EntityFrameworkCore;
using EventService.Model;

namespace EventService.Data.Repositories;

/// <summary>
/// Specific queries for events
/// </summary>
public class EventRepository : Repository<Event>, IEventRepository
{
    public EventRepository(EventServiceDbContext context)
        : base(context)
    {
    }

    /// <summary>
    /// Returns all events for an attendee
    /// </summary>
    public IEnumerable<Event> GetByAttendee(int uid)
    {
        var events = new List<Event>();
        return events;
    }

    /// <summary>
    /// Get all events with dependencies
    /// </summary>
    public IEnumerable<Event> GetAllEvents()
    {
        var events = _context.Pattern.Include(p => p.Sessions)
                     .Select(p => p.Event);

        return events;
    }

    /// <summary>
    /// Get an event by its unique id
    /// </summary>
    public Event? GetEventById(int uid)
    {
        var evnt = _context.Pattern
                   .Include(p => p.Sessions)
                   .Where(p => p.Event.Id == uid)
                   .Select(p => p.Event)
                   .FirstOrDefault();

        return evnt;
    }

    /// <summary>
    /// Returns all events a person organized
    /// </summary>
    public IEnumerable<Event> GetByOrganizers(int uid)
    {
        var events = _context.Session.Include(s => s.Attendances)
             .Where(s => s.Attendances.Any(a => a.PersonId == uid && a.RoleCode == "MDRT"))
             .Select(s => s.Pattern).ToList().Select(x => x.Event).ToList();

        return events;
    }

    /// <summary>
    /// Get all attendees (participants) of a specific event
    /// </summary>
    public IEnumerable<Person> GetAttendees(int uid)
    {
        var attendees = (_context.Session.Include(s => s.Attendances)
           .Where(s => s.Pattern.EventId == uid)
           .SelectMany(s => s.Attendances))
           .Where(a => a.RoleCode == "PART")
           .Select(a => a.Person).Distinct();

        return attendees.ToList();
    }

    /// <summary>
    /// Get all attendees (participants and moderator) of a specific event
    /// </summary>
    public IEnumerable<Person> GetAllAttendees(int uid)
    {
        var attendees = (_context.Session.Include(s => s.Attendances)
              .Where(s => s.Pattern.EventId == uid)
              .SelectMany(s => s.Attendances))
              .Select(a => a.Person).Distinct();

        return attendees.ToList();
    }

    public IEnumerable<Person> GetRegisterees(int uid)
    {
        var registerees = (_context.Registration
            .Where(s => s.EventId == uid && s.RoleCode == "PART"))
            .Select(a => a.Person).Distinct();

        return registerees.ToList();
    }

    public IEnumerable<Person> GetAllRegisterees(int uid)
    {
        var registerees = (_context.Registration
            .Where(s => s.EventId == uid))
            .Select(a => a.Person).Distinct();

        return registerees.ToList();
    }

    public IEnumerable<Person> GetOrganizers(int uid)
    {
        var organizers = (_context.Session.Include(s => s.Attendances)
            .Where(s => s.Pattern.EventId == uid && s.Attendances.Any(a => a.RoleCode == "MDRT"))
            .SelectMany(s => s.Attendances))
            .Select(a => a.Person).Distinct();
        return organizers.ToList();
    }

    /// <summary>
    /// Get all future/upcoming meetings within 21 days
    /// </summary>
    public IEnumerable<Event> GetUpcomingMeetings()
    {
        var upcomingDate = DateTime.Now.AddDays(21);
        var upcoming = _context.Pattern.Include(p => p.Sessions)
                       .Where(p => p.EndDate >= DateTime.Now && p.EndDate <= upcomingDate)
                       .Select(a => a.Event).Distinct().ToList();

        return upcoming;
    }

    /// <summary>
    /// Get all past meetings
    /// </summary>
    public IEnumerable<Event> GetPastMeetings()
    {
        var past = _context.Pattern.Include(p => p.Sessions)
                   .Where(p => p.EndDate < DateTime.Now)
                   .Select(a => a.Event).Distinct().ToList();

        return past;
    }

    public IEnumerable<Event> GetEventByDate(DateTime date)
    {
        var events = _context.Pattern.Include(p => p.Sessions)
                      .Where(p => p.StartDate.Date == date.Date)
                      .Select(a => a.Event).Distinct().ToList();

        return events;
    }

    /// <summary>
    /// Return event registrants given an event id
    /// </summary>
    public IEnumerable<Event> GetRegistrants(int uid)
    {
        var events = _context.Event
            .Where(e => e.Id == uid);

        return events;
    }

    /// <summary>
    /// Given an event and person, this function creates an attendance record
    /// </summary>
    public bool SignIn(int eventId, int personId)
    {
        var personRep = new PersonRepository(_context);
        var evnt = GetEventById(eventId);
        var person = personRep.GetByID(personId);
        var session = evnt?.Patterns.Select(x => x.Sessions).FirstOrDefault();
        var sessionId = session?.Select(r => r.SessionId).FirstOrDefault() ?? 0;
        var currDate = DateTime.Now;
        if (evnt != null && person != null)
        {
            var att = new Attendance
            {
                CreatedDate = currDate,
                ParticipatedDate = currDate,
                RoleCode = "PART",
                SessionId = sessionId,
                Person = person
            };

            _context.Attendance.Add(att);
            _context.SaveChanges();

            return true;
        }

        return false;
    }

    /// <summary>
    /// Given an event and person, this function creates a registration record
    /// </summary>
    public string Register(int eventId, int personId, bool IsOrganizer)
    {
        var personRep = new PersonRepository(_context);
        var evnt = GetEventById(eventId);
        var person = personRep.GetByID(personId);

        if (evnt != null && person != null)
        {
            var registerCount = evnt.Registrations.Count(s => s.RoleCode == "PART");
            var currDate = DateTime.Now;
            int eventRegCount = 0;
            var maxCount = new List<EventMaxCount>(evnt.EventMaxCount);
            if (maxCount.Count > 0)
            {
                eventRegCount = maxCount[0].eventMaxCount;
            }

            var register = new Registration
            {
                CreatedDate = currDate,
                AssignmentDate = currDate,
                RoleCode = "PART",
                EventId = eventId,
                Person = person
            };
            if (IsOrganizer || eventRegCount == 0 || eventRegCount > registerCount)
            {
                _context.Registration.Add(register);
                _context.SaveChanges();
                return "";
            }
            else return "Registration maximum limit has been reached. Please contact meeting organizer";
        }
        return "Person/Event couldn't be found.";
    }

    /// <summary>
    /// Given an event and person, this function deletes a registration record
    /// </summary>
    public string Unregister(int eventId, int personId)
    {
        var evnt = GetEventById(eventId);
        var register = evnt?.Registrations.FirstOrDefault(s => s.PersonId == personId && s.RoleCode == "PART");
        if (register != null)
        {
            _context.Registration.Remove(register);
            _context.SaveChanges();
            return "";
        }
        else
        {
            return "User not registered";
        }
    }

    /// <summary>
    /// Given an event, returns the registration count status
    /// </summary>
    public string registrationCount(int eventId)
    {
        var evnt = GetEventById(eventId);
        if (evnt != null)
        {
            var registerCount = evnt.Registrations.Count(s => s.RoleCode == "PART");
            int eventRegCount = 0;
            var maxCount = new List<EventMaxCount>(evnt.EventMaxCount);
            if (maxCount.Count > 0)
            {
                eventRegCount = maxCount[0].eventMaxCount;
                if (eventRegCount == registerCount)
                {
                    return "Registration is now closed. Please contact the Meeting Organizer for further help";
                }
            }
            return "";
        }
        return "Event not found";
    }

    /// <summary>
    /// Given an event and person, checks if user has already signed in
    /// </summary>
    public bool IsSignedIn(int eventId, int personId)
    {
        var personRep = new PersonRepository(_context);
        var evnt = GetEventById(eventId);
        var person = personRep.GetByID(personId);

        if (evnt != null && person != null)
        {
            var sessions = evnt.Patterns.Select(x => x.Sessions).FirstOrDefault();
            if (sessions != null)
            {
                return sessions.SelectMany(s => s.Attendances)
                    .Any(a => a.PersonId == personId && a.RoleCode == "PART");
            }
        }

        return false;
    }

    public bool IsRegister(int eventId, int personId)
    {
        var personRep = new PersonRepository(_context);
        var evnt = GetEventById(eventId);
        var person = personRep.GetByID(personId);

        if (evnt != null && person != null)
        {
            return evnt.Registrations.Any(a => a.PersonId == personId && a.RoleCode == "PART");
        }

        return false;
    }

    public string deleteEvent(int eventId)
    {
        var evnt = _context.Pattern.Include(p => p.Sessions)
                  .Where(p => p.Event.Id == eventId)
                  .Select(p => p.Event)
                  .FirstOrDefault();

        if (evnt != null)
        {
            var patterns = evnt.Patterns;
            var sessions = evnt.Patterns.Select(x => x.Sessions).FirstOrDefault();
            if (sessions != null)
            {
                var attendance = sessions.SelectMany(a => a.Attendances);
                // Remove attendances first
                _context.Attendance.RemoveRange(attendance);
                // Remove sessions
                _context.Session.RemoveRange(sessions);
            }
            // Remove patterns
            _context.Pattern.RemoveRange(patterns);
            // Remove registrations
            var registration = evnt.Registrations;
            _context.Registration.RemoveRange(registration);
            // Remove EventMaxCount
            var eventCount = evnt.EventMaxCount;
            _context.EventMaxCount.RemoveRange(eventCount);
            // Remove event
            _context.Event.Remove(evnt);
            _context.SaveChanges();

            return "Success";
        }
        else
        {
            return "Event cannot be deleted";
        }
    }
}
