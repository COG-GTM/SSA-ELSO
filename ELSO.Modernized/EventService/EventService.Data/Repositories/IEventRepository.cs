using EventService.Model;

namespace EventService.Data.Repositories;

public interface IEventRepository
{
    IEnumerable<Event> GetAllEvents();
    Event? GetEventById(int uid);
    IEnumerable<Event> GetByAttendee(int uid);
    IEnumerable<Event> GetByOrganizers(int uid);
    IEnumerable<Event> GetUpcomingMeetings();
    IEnumerable<Event> GetPastMeetings();
    IEnumerable<Event> GetEventByDate(DateTime date);
    IEnumerable<Event> GetRegistrants(int uid);
    IEnumerable<Person> GetAttendees(int uid);
    IEnumerable<Person> GetAllAttendees(int uid);
    IEnumerable<Person> GetRegisterees(int uid);
    IEnumerable<Person> GetAllRegisterees(int uid);
    IEnumerable<Person> GetOrganizers(int uid);
    bool SignIn(int eventId, int personId);
    string Register(int eventId, int personId, bool IsOrganizer);
    string Unregister(int eventId, int personId);
    bool IsSignedIn(int eventId, int personId);
    bool IsRegister(int eventId, int personId);
    string registrationCount(int eventId);
    string deleteEvent(int eventId);
    void Insert(Event entity);
    void Update(Event entity);
}
