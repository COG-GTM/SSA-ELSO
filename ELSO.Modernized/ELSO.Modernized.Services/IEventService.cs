using System;
using System.Collections.Generic;
using ELSO.Modernized.Model;

namespace ELSO.Modernized.Services
{
    public interface IEventService
    {
        IEnumerable<Event> GetAll();
        IEnumerable<Event> GetEventByDate(DateTime date);
        IEnumerable<Event> GetPastEvents();
        IEnumerable<Event> GetEventByPerson(int uid);
        IEnumerable<Event> UpcomingMeetings();
        IEnumerable<Person> GetAllRegisterees(int uid);
        IEnumerable<Person> GetRegisterees(int uid);
        IEnumerable<Person> GetAttendees(int uid);
        IEnumerable<Person> GetAllAttendees(int uid);
        Event? GetEventByUID(int uid);
        void AddPersonToEvent(int personUID, int eventUID);
        void Save(Event evnt);
        bool IsSignedIn(int eventId, int personId);
        bool SignIn(int eventId, int personId);
        bool IsRegister(int eventId, int personId);
        string Register(int eventId, int personId, bool IsOrganizer);
        string Unregister(int eventId, int personId);
        string registrationCount(int eventId);
        string deleteEvent(int eventId);
    }
}
