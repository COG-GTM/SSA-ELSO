using System.Collections.Generic;
using ELSO.Modernized.Model;

namespace ELSO.Modernized.Services
{
    public interface IPersonService
    {
        Person? GetPersonByPin(string pin);
        Person? GetByEmail(string email);
        IEnumerable<Person> GetAll();
        IEnumerable<Event> GetOrganizerEvents(int organizerId);
        void Save(Person person);
        Person? getUserInfobyPIN(string pin);
        Person? getUserInfobyEmail(string email);
        Person? getUserfromAD(string? pin = null, string? emailAddress = null);
        bool isAuthenticated(string PIN, string domain);
    }
}
