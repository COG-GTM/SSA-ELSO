using EventService.Model;

namespace EventService.Core.Services;

public interface IEventService
{
    IEnumerable<Event> GetAll();
    Event? GetEventByUID(int uid);
    IEnumerable<Event> GetPastEvents();
    IEnumerable<Event> UpcomingMeetings();
    IEnumerable<Event> GetEventByDate(DateTime date);
    IEnumerable<Event> GetEventByPerson(int uid);
    IEnumerable<Person> GetAttendees(int uid);
    IEnumerable<Person> GetAllAttendees(int uid);
    IEnumerable<Person> GetRegisterees(int uid);
    IEnumerable<Person> GetAllRegisterees(int uid);
    void Save(Event evnt);
    bool SignIn(int eventId, int personId);
    bool IsSignedIn(int eventId, int personId);
    bool IsRegister(int eventId, int personId);
    string Register(int eventId, int personId, bool IsOrganizer);
    string Unregister(int eventId, int personId);
    string registrationCount(int eventId);
    string deleteEvent(int eventId);
}
