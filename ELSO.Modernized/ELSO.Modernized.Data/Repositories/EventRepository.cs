using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using ELSO.Modernized.Model;

namespace ELSO.Modernized.Data.Repositories
{
    public class EventRepository : Repository<Event>
    {
        public EventRepository(ELSODbContext context)
            : base(context)
        {
        }

        public IEnumerable<Event> GetByAttendee(int uid)
        {
            var events = new List<Event>();
            return events;
        }

        public IEnumerable<Event> GetAllEvents()
        {
            var events = _context.Events
                         .Include(e => e.Patterns)
                             .ThenInclude(p => p.Sessions)
                                 .ThenInclude(s => s.Attendances)
                                     .ThenInclude(a => a.Person)
                         .Include(e => e.Registrations)
                             .ThenInclude(r => r.Person)
                         .Include(e => e.EventMaxCount)
                         .Where(e => e.Patterns.Any())
                         .ToList();
            return events;
        }

        public Event? GetEventById(int uid)
        {
            var evnt = _context.Patterns
                       .Include(p => p.Sessions)
                       .Include(p => p.Event)
                           .ThenInclude(e => e.Registrations)
                               .ThenInclude(r => r.Person)
                       .Include(p => p.Event)
                           .ThenInclude(e => e.EventMaxCount)
                       .Include(p => p.Event)
                           .ThenInclude(e => e.Patterns)
                               .ThenInclude(p2 => p2.Sessions)
                                   .ThenInclude(s => s.Attendances)
                                       .ThenInclude(a => a.Person)
                       .Where(p => p.Event.Id == uid)
                       .Select(p => p.Event)
                       .FirstOrDefault();

            return evnt;
        }

        public IEnumerable<Event> GetByOrganizers(int uid)
        {
            var events = _context.Sessions
                 .Include(s => s.Attendances)
                 .Include(s => s.Pattern)
                     .ThenInclude(p => p.Event)
                 .Where(s => s.Attendances.Any(a => a.PersonId == uid && a.RoleCode == "MDRT"))
                 .Select(s => s.Pattern)
                 .ToList()
                 .Select(x => x.Event)
                 .ToList();

            return events;
        }

        public IEnumerable<Person> GetAttendees(int uid)
        {
            var attendees = _context.Sessions
               .Include(s => s.Attendances)
                   .ThenInclude(a => a.Person)
               .Include(s => s.Pattern)
               .Where(s => s.Pattern.EventId == uid)
               .SelectMany(s => s.Attendances)
               .Where(a => a.RoleCode == "PART")
               .Select(a => a.Person)
               .Distinct();

            return attendees.ToList();
        }

        public IEnumerable<Person> GetAllAttendees(int uid)
        {
            var attendees = _context.Sessions
                  .Include(s => s.Attendances)
                      .ThenInclude(a => a.Person)
                  .Include(s => s.Pattern)
                  .Where(s => s.Pattern.EventId == uid)
                  .SelectMany(s => s.Attendances)
                  .Select(a => a.Person)
                  .Distinct();

            return attendees.ToList();
        }

        public IEnumerable<Person> GetRegisterees(int uid)
        {
            var registerees = _context.Registrations
                .Include(r => r.Person)
                .Where(s => s.EventId == uid && s.RoleCode == "PART")
                .Select(a => a.Person)
                .Distinct();

            return registerees.ToList();
        }

        public IEnumerable<Person> GetAllRegisterees(int uid)
        {
            var registerees = _context.Registrations
                .Include(r => r.Person)
                .Where(s => s.EventId == uid)
                .Select(a => a.Person)
                .Distinct();

            return registerees.ToList();
        }

        public IEnumerable<Person> GetOrganizers(int uid)
        {
            var organizers = _context.Sessions
                .Include(s => s.Attendances)
                    .ThenInclude(a => a.Person)
                .Include(s => s.Pattern)
                .Where(s => s.Pattern.EventId == uid && s.Attendances.Any(a => a.RoleCode == "MDRT"))
                .SelectMany(s => s.Attendances)
                .Select(a => a.Person)
                .Distinct();

            return organizers.ToList();
        }

        public IEnumerable<Event> GetUpcomingMeetings()
        {
            var upcomingDate = DateTime.Now.AddDays(21);
            var upcoming = _context.Patterns
                           .Include(p => p.Sessions)
                           .Where(p => p.EndDate >= DateTime.Now && p.EndDate <= upcomingDate)
                           .Select(a => a.Event)
                           .Distinct()
                           .ToList();

            return upcoming;
        }

        public IEnumerable<Event> GetPastMeetings()
        {
            var past = _context.Patterns
                       .Include(p => p.Sessions)
                       .Where(p => p.EndDate < DateTime.Now)
                       .Select(a => a.Event)
                       .Distinct()
                       .ToList();

            return past;
        }

        public IEnumerable<Event> GetEventByDate(DateTime date)
        {
            var events = _context.Patterns
                          .Include(p => p.Sessions)
                          .Where(p => p.StartDate.Date == date.Date)
                          .Select(a => a.Event)
                          .Distinct()
                          .ToList();

            return events;
        }

        public IEnumerable<Event> GetRegistrants(int uid)
        {
            var events = _context.Events
                .Where(e => e.Id == uid);

            return events;
        }

        public bool SignIn(int eventId, int personId)
        {
            var personRepo = new PersonRepository(_context);
            var evnt = GetEventById(eventId);
            var person = personRepo.GetByID(personId);

            if (evnt == null || person == null)
            {
                return false;
            }

            var session = evnt.Patterns.Select(x => x.Sessions).FirstOrDefault();
            if (session == null)
            {
                return false;
            }

            var sessionId = session.Select(r => r.SessionId).FirstOrDefault();
            var currDate = DateTime.Now;

            var att = new Attendance
            {
                CreatedDate = currDate,
                ParticipatedDate = currDate,
                RoleCode = "PART",
                SessionId = sessionId,
                Person = person
            };

            _context.Attendances.Add(att);
            _context.SaveChanges();

            return true;
        }

        public string Register(int eventId, int personId, bool IsOrganizer)
        {
            var personRepo = new PersonRepository(_context);
            var evnt = GetEventById(eventId);
            var person = personRepo.GetByID(personId);

            if (evnt == null || person == null)
            {
                return "Person/Event couldn't be found.";
            }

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
                _context.Registrations.Add(register);
                _context.SaveChanges();
                return "";
            }
            else
            {
                return "Registration maximum limit has been reached. Please contact meeting organizer";
            }
        }

        public string Unregister(int eventId, int personId)
        {
            var evnt = GetEventById(eventId);
            if (evnt == null)
            {
                return "User not registered";
            }

            var register = evnt.Registrations.FirstOrDefault(s => s.PersonId == personId && s.RoleCode == "PART");
            if (register != null)
            {
                _context.Registrations.Remove(register);
                _context.SaveChanges();
                return "";
            }
            else
            {
                return "User not registered";
            }
        }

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

        public bool IsSignedIn(int eventId, int personId)
        {
            var personRepo = new PersonRepository(_context);
            var evnt = GetEventById(eventId);
            var person = personRepo.GetByID(personId);

            if (evnt != null && person != null)
            {
                var sessions = evnt.Patterns.Select(x => x.Sessions).FirstOrDefault();
                if (sessions != null)
                {
                    return sessions.SelectMany(s => s.Attendances).Any(a => a.PersonId == personId && a.RoleCode == "PART");
                }
            }

            return false;
        }

        public bool IsRegister(int eventId, int personId)
        {
            var personRepo = new PersonRepository(_context);
            var evnt = GetEventById(eventId);
            var person = personRepo.GetByID(personId);

            if (evnt != null && person != null)
            {
                return evnt.Registrations.Any(a => a.PersonId == personId && a.RoleCode == "PART");
            }

            return false;
        }

        public string deleteEvent(int eventId)
        {
            var evnt = _context.Patterns
                      .Include(p => p.Sessions)
                          .ThenInclude(s => s.Attendances)
                      .Include(p => p.Event)
                          .ThenInclude(e => e.Registrations)
                      .Include(p => p.Event)
                          .ThenInclude(e => e.EventMaxCount)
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
                    // remove attendances first
                    _context.Attendances.RemoveRange(attendance);
                    // remove Sessions
                    _context.Sessions.RemoveRange(sessions);
                }
                // remove patterns
                _context.Patterns.RemoveRange(patterns);
                // remove Registrations
                var registration = evnt.Registrations;
                _context.Registrations.RemoveRange(registration);
                // remove EventMaxCount
                var eventCount = evnt.EventMaxCount;
                _context.EventMaxCounts.RemoveRange(eventCount);
                // remove Event
                _context.Events.Remove(evnt);
                _context.SaveChanges();

                return "Success";
            }
            else
            {
                return "Event cannot be deleted";
            }
        }
    }
}
