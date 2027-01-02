using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client.Shared.Services;
using Refit;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

public sealed class AttachmentServiceDelegate(IFileApi api, Uri apiAddress) : IAttachmentServiceDelegate
{
    public Task<ServiceResult<bool>> UploadAsync(AttachmentUpload upload, CancellationToken cancellationToken) =>
        ReachAsync(() => ServiceCalls.CallAsync(() => api.UploadAsync(upload, cancellationToken)));

    public Task<ServiceResult<bool>> DeleteAsync(DeletePendingAttachment removal, CancellationToken cancellationToken) =>
        ReachAsync(() => ServiceCalls.CallAsync(() => api.DeleteAsync(removal, cancellationToken)));

    public Task<ServiceResult<AttachmentInfoDto[]>> GetAttachmentsInfoAsync(int ticketId, CancellationToken cancellationToken) =>
        ReachAsync(() => ServiceCalls.CallAsync(async () =>
            (await api.GetAttachmentsInfoAsync(ticketId, cancellationToken)).Select(file => file with { Url = new Uri(apiAddress, file.Url).AbsoluteUri }).ToArray()));

    public string FileAddress(int ticketId, string fileName) =>
        new Uri(apiAddress, $"api/file/{ticketId}/{Uri.EscapeDataString(fileName)}").AbsoluteUri;

    /// <summary>
    /// A request that never got an answer is a failure like any other (Refit's generated client wraps it in its <c>ApiRequestException</c>): the
    /// API ends the connection on a file that is too large, and the file then says that it was not uploaded.
    /// </summary>
    private static async Task<ServiceResult<T>> ReachAsync<T>(Func<Task<ServiceResult<T>>> call)
    {
        try
        {
            return await call();
        }
        catch (ApiRequestException)
        {
            return ServiceResult.Failed<T>(ServiceCalls.Unreachable);
        }
    }
}
