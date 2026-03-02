using ELSO.Modernized.Model;

namespace ELSO.Modernized.Data.Repositories
{
    public class PersonRepository : Repository<Person>
    {
        public PersonRepository(ELSODbContext context)
            : base(context)
        {
        }
    }
}
