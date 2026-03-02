using System;
using System.Collections.Generic;
using System.Linq;
using ELSO.Modernized.Data.Repositories;
using ELSO.Modernized.Model;

namespace ELSO.Modernized.Services
{
    public class PersonService : IPersonService
    {
        private readonly UnitOfWork _uow;

        public PersonService(UnitOfWork uow)
        {
            _uow = uow;
        }

        public Person? GetPersonByPin(string pin)
        {
            return _uow.PeopleRepository.Get(a => a.SSA_PIN == pin).FirstOrDefault();
        }

        public IEnumerable<Person> GetAll()
        {
            return _uow.PeopleRepository.Get();
        }

        public Person? GetByEmail(string email)
        {
            return _uow.PeopleRepository
                .Get(a => a.Email != null && a.Email.ToLower() == email.ToLower())
                .OrderByDescending(a => a.CreatedDate)
                .FirstOrDefault();
        }

        public void Save(Person person)
        {
            if (person.Id > 0)
            {
                _uow.PeopleRepository.Update(person);
            }
            else
            {
                if (person.Phone != null)
                {
                    person.Phone = person.Phone.Replace("Black berry", "BB");
                    person.Phone = person.Phone.Substring(0, Math.Min(30, person.Phone.Length));
                }
                if (person.FirstName != null)
                {
                    var index = person.FirstName.IndexOf("Contractor");
                    if (index != -1) { person.FirstName = person.FirstName.Remove(index); }
                }
                _uow.PeopleRepository.Insert(person);
            }
            _uow.Save();
        }

        public IEnumerable<Event> GetOrganizerEvents(int organizerId)
        {
            return _uow.EventRepository.GetByOrganizers(organizerId);
        }

        public Person? getUserInfobyPIN(string pin)
        {
            Person? person = null;
            Person? personDB = null;

            person = getUserfromAD(pin);
            if (person != null)
            {
                personDB = _uow.PeopleRepository.Get(a => a.SSA_PIN == pin).FirstOrDefault();
                if (personDB != null && (person.SSA_PIN == personDB.SSA_PIN))
                {
                    if (person.LastName != personDB.LastName)
                    {
                        personDB.LastName = person.LastName;
                    }
                    if (person.Phone != personDB.Phone)
                    {
                        personDB.Phone = person.Phone;
                    }
                    if (person.Email != personDB.Email)
                    {
                        personDB.Email = person.Email;
                    }
                    Save(personDB);
                    return personDB;
                }
                else
                {
                    Save(person);
                    return person;
                }
            }
            return person;
        }

        public Person? getUserInfobyEmail(string email)
        {
            Person? person = null;
            Person? personDB = null;

            personDB = GetByEmail(email);
            if (personDB != null)
            {
                return personDB;
            }

            person = getUserfromAD(null, email);
            if (person != null && person.Id == 0)
            {
                Save(person);
                return person;
            }

            return person;
        }

        public Person? getUserfromAD(string? pin = null, string? emailAddress = null)
        {
            // TODO: Replace with identity provider integration (AD not available in container)
            var person = new Person();
            if (!string.IsNullOrEmpty(pin))
            {
                person.SSA_PIN = pin;
                person.FirstName = "Mock";
                person.LastName = "User";
                person.Email = $"{pin}@ssa.gov";
                person.Organization = "SSA";
            }
            else if (!string.IsNullOrEmpty(emailAddress))
            {
                person.Email = emailAddress;
                person.FirstName = "Mock";
                person.LastName = "User";
                person.Organization = "SSA";
            }
            else
            {
                return null;
            }
            return person;
        }

        public bool isAuthenticated(string PIN, string domain)
        {
            // TODO: Replace with identity provider integration (AD not available in container)
            return false;
        }
    }
}
