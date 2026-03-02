using System.Collections.Generic;
using ELSO.Modernized.Model;

namespace ELSO.Modernized.Web.ViewModel
{
    public class PersonViewModel
    {
        public int Id { get; set; }
        public string? FirstName { get; set; }
        public string? LastName { get; set; }
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public string? Organization { get; set; }
        public string? SignedInDate { get; set; }

        public static PersonViewModel CreateViewModel(Person person)
        {
            if (person.FirstName != null)
            {
                int indexORG = person.FirstName.IndexOf("Contractor");
                if (indexORG != -1) { person.FirstName = person.FirstName.Remove(indexORG); }
            }
            return new PersonViewModel
            {
                Id = person.Id,
                FirstName = person.FirstName,
                LastName = person.LastName,
                Email = person.Email,
                Phone = person.Phone,
                Organization = person.Organization,
            };
        }
    }
}
