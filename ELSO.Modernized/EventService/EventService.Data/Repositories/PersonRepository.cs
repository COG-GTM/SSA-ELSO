using EventService.Model;

namespace EventService.Data.Repositories;

/// <summary>
/// Database-only person repository (no GAL/AD integration).
/// GAL and Active Directory lookups are out of scope for the EventService slice.
/// </summary>
public class PersonRepository : Repository<Person>
{
    public PersonRepository(EventServiceDbContext context)
        : base(context)
    {
    }
}
