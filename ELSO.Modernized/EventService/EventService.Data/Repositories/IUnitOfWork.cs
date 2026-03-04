namespace EventService.Data.Repositories;

public interface IUnitOfWork : IDisposable
{
    IEventRepository EventRepository { get; }
    PersonRepository PeopleRepository { get; }
    void Save();
}
