using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client.Shared.Services;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

public sealed class AttachmentServiceDelegate(IFileApi api, Uri apiAddress) : IAttachmentServiceDelegate
{
    public Task<ServiceResult<bool>> UploadAsync(AttachmentUpload upload, CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.UploadAsync(upload, cancellationToken));

    public Task<ServiceResult<bool>> DeleteAsync(DeletePendingAttachment removal, CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(() => api.DeleteAsync(removal, cancellationToken));

    public Task<ServiceResult<AttachmentInfoDto[]>> GetAttachmentsInfoAsync(int ticketId, CancellationToken cancellationToken) =>
        ServiceCalls.CallAsync(async () =>
            (await api.GetAttachmentsInfoAsync(ticketId, cancellationToken)).Select(file => file with { Url = new Uri(apiAddress, file.Url).AbsoluteUri }).ToArray());

    public string FileAddress(int ticketId, string fileName) =>
        new Uri(apiAddress, $"api/file/{ticketId}/{Uri.EscapeDataString(fileName)}").AbsoluteUri;
}
