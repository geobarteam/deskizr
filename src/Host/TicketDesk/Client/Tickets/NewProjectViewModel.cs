using Deskizr.Contracts.Tickets;
using Microsoft.AspNetCore.Components;

namespace Deskizr.Host.TicketDesk.Client.Tickets;

public sealed class NewProjectViewModel(IProjectSettingsServiceDelegate projects, NavigationManager navigation) : INewProjectViewModel
{
    public ProjectForm Model { get; } = new();

    public IReadOnlyList<string> Errors { get; private set; } = [];

    public void Refused() => Errors = [];

    public async Task SubmitAsync()
    {
        Errors = await projects.CreateAsync(Model with { }, CancellationToken.None);
        if (Errors.Count == 0)
        {
            navigation.NavigateTo(ProjectPages.List);
        }
    }
}
