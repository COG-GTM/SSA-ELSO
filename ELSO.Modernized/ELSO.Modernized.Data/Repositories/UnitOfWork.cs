using System;

namespace ELSO.Modernized.Data.Repositories
{
    public class UnitOfWork : IDisposable
    {
        private readonly ELSODbContext _context;
        private EventRepository? _eventRepo;
        private PersonRepository? _peopleRepo;
        private PatternTypeRepository? _patternTypeRepo;

        public UnitOfWork(ELSODbContext context)
        {
            _context = context;
        }

        public PatternTypeRepository PatternTypeRepo
        {
            get
            {
                if (_patternTypeRepo == null)
                {
                    _patternTypeRepo = new PatternTypeRepository(_context);
                }
                return _patternTypeRepo;
            }
        }

        public PersonRepository PeopleRepository
        {
            get
            {
                if (_peopleRepo == null)
                {
                    _peopleRepo = new PersonRepository(_context);
                }
                return _peopleRepo;
            }
        }

        public EventRepository EventRepository
        {
            get
            {
                if (_eventRepo == null)
                {
                    _eventRepo = new EventRepository(_context);
                }
                return _eventRepo;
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
}
