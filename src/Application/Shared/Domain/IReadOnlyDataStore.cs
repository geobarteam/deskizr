namespace Deskizr.Application.Shared.Domain;

/// <summary>The read-only view of the data store, for the queries (BR-4): no tracking, no saving. Shared/Infrastructure implements it.</summary>
public interface IReadOnlyDataStore
{
    IQueryable<T> Query<T>()
        where T : class;
}
