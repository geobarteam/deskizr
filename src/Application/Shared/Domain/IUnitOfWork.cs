namespace Deskizr.Application.Shared.Domain;

/// <summary>A handler saves once, here, after it changed what it loaded through a repository (BR-6). Queries never save (BR-4).</summary>
public interface IUnitOfWork
{
    Task SaveAsync(CancellationToken cancellationToken);
}
