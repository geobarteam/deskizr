namespace Deskizr.Application.Shared.Domain;

/// <summary>Who makes the request, as the host knows it. A handler takes the user from here, never from the caller's input (BR-10).</summary>
public interface ICurrentUser
{
    /// <summary>The signed-in user's id, or null for an anonymous call.</summary>
    Guid? Id { get; }
}
