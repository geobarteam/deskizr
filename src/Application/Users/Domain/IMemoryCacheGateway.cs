namespace Deskizr.Application.Users.Domain;

/// <summary>
/// The gateway to what the API keeps in memory (roadmap item P-025, DEV-21): the user display names (<c>GetUserDisplayInfoQuery</c>), the
/// only cache the original's restart forgot.
/// </summary>
public interface IMemoryCacheGateway
{
    void Clear();
}
