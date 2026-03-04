namespace EventService.Data.Repositories;

public class UnitOfWork : IUnitOfWork
{
    private readonly EventServiceDbContext _context;
    private EventRepository? _eventRepo;
    private PersonRepository? _peopleRepo;

    public UnitOfWork(EventServiceDbContext context)
    {
        _context = context;
    }

    public IEventRepository EventRepository
    {
        get
        {
            _eventRepo ??= new EventRepository(_context);
            return _eventRepo;
        }
    }

    public PersonRepository PeopleRepository
    {
        get
        {
            _peopleRepo ??= new PersonRepository(_context);
            return _peopleRepo;
        }
    }

    public void Save()
    {
        _context.SaveChanges();
    }

    private bool disposed = false;

    protected virtual void Dispose(bool disposing)
    {
        if (!disposed)
        {
            if (disposing)
            {
                _context.Dispose();
            }
        }
        disposed = true;
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }
}
