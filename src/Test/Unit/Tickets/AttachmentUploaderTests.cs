using Deskizr.Contracts.Tickets;
using Deskizr.Host.TicketDesk.Client.Shared.Services;
using Deskizr.Host.TicketDesk.Client.Tickets;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;

namespace Deskizr.Test.Unit.Tickets;

/// <summary>P-015 and slice 11 of the spec DesignSystem: the files of an upload area, sent, deleted and remembered without a script.</summary>
public sealed class AttachmentUploaderTests
{
    /// <summary>The longest request the API reads: ASP.NET Core's own limit, 30,000,000 bytes.</summary>
    private const long LongestRequest = 30_000_000;

    private readonly IAttachmentServiceDelegate _files = Substitute.For<IAttachmentServiceDelegate>();

    private readonly AttachmentUploader _uploader;

    public AttachmentUploaderTests()
    {
        _uploader = new AttachmentUploader(_files);
        _files.UploadAsync(Arg.Any<AttachmentUpload>(), Arg.Any<CancellationToken>()).Returns(ServiceResult.Ok(true));
    }

    /// <summary>A file no request can carry is not even read: a very large one would use up the browser's memory.</summary>
    [Theory]
    [Trait("AC", "AC-18")]
    [InlineData(LongestRequest, UploadFileState.Sent, 1)]
    [InlineData(LongestRequest + 1, UploadFileState.Failed, 0)]
    public async Task A_file_longer_than_any_request_fails_without_being_read(long size, UploadFileState state, int read)
    {
        var file = File("film.mp4", size);
        file.OpenReadStream(Arg.Any<long>(), Arg.Any<CancellationToken>()).Returns(_ => new MemoryStream(new byte[size]));
        await _uploader.StartAsync(Guid.NewGuid(), null);

        await _uploader.AddAsync(file);

        _uploader.Files.ShouldHaveSingleItem().State.ShouldBe(state);
        file.ReceivedCalls().Count(call => call.GetMethodInfo().Name == nameof(IBrowserFile.OpenReadStream)).ShouldBe(read);
    }

    /// <summary>A file the browser cannot read any more, such as one deleted after it was chosen.</summary>
    [Theory]
    [Trait("AC", "AC-18")]
    [InlineData(typeof(JSException))]
    [InlineData(typeof(IOException))]
    public async Task A_file_that_cannot_be_read_fails_and_is_not_sent(Type failure)
    {
        var file = File("gone.txt", 5);
        file.OpenReadStream(Arg.Any<long>(), Arg.Any<CancellationToken>()).Throws((Exception)Activator.CreateInstance(failure, "The file is gone.")!); // both have this constructor
        await _uploader.StartAsync(Guid.NewGuid(), null);

        await _uploader.AddAsync(file);

        _uploader.Files.ShouldHaveSingleItem().State.ShouldBe(UploadFileState.Failed);
        await _files.DidNotReceiveWithAnyArgs().UploadAsync(default!, default);
    }

    /// <summary>A file still on its way when its form goes does not come back into the next form.</summary>
    [Fact]
    [Trait("AC", "AC-18")]
    public async Task A_file_sent_after_its_form_went_is_not_in_the_next()
    {
        var answer = new TaskCompletionSource<ServiceResult<bool>>();
        _files.UploadAsync(Arg.Any<AttachmentUpload>(), Arg.Any<CancellationToken>()).Returns(answer.Task);
        var file = File("plan.txt", 1);
        file.OpenReadStream(Arg.Any<long>(), Arg.Any<CancellationToken>()).Returns(_ => new MemoryStream([1]));
        await _uploader.StartAsync(Guid.NewGuid(), null);
        var adding = _uploader.AddAsync(file);
        _uploader.Files.Count.ShouldBe(1);

        _uploader.Stop();
        await _uploader.StartAsync(Guid.NewGuid(), null);
        answer.SetResult(ServiceResult.Ok(true));
        await adding;

        _uploader.Files.ShouldBeEmpty();
    }

    /// <summary>The attached files removed are remembered in their order, and nothing is deleted before the form is sent.</summary>
    [Fact]
    [Trait("Item", "P-015")]
    [Trait("AC", "AC-18")]
    public async Task The_attached_files_removed_are_remembered()
    {
        _files.GetAttachmentsInfoAsync(4, Arg.Any<CancellationToken>()).Returns(ServiceResult.Ok<AttachmentInfoDto[]>(
            [new("a.txt", 1, true, "text/plain", "a"), new("b.txt", 1, true, "text/plain", "b"), new("c.txt", 1, true, "text/plain", "c")]));
        await _uploader.StartAsync(Guid.NewGuid(), 4);
        _uploader.Files.Count.ShouldBe(3);

        await _uploader.RemoveAsync(_uploader.Files[2]);
        await _uploader.RemoveAsync(_uploader.Files[0]);

        (_uploader.Removed, _uploader.Files.ShouldHaveSingleItem().Name).ShouldBe(("c.txt,a.txt", "b.txt"));
        await _files.DidNotReceiveWithAnyArgs().DeleteAsync(default!, default);
    }

    private static IBrowserFile File(string name, long size)
    {
        var file = Substitute.For<IBrowserFile>();
        file.Name.Returns(name);
        file.Size.Returns(size);
        file.ContentType.Returns("application/octet-stream");
        return file;
    }
}
