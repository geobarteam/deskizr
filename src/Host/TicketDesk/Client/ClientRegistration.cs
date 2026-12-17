using System.Text.Json.Serialization;
using Deskizr.Contracts.Home;
using Deskizr.Contracts.Tickets;
using Deskizr.Contracts.Users;
using Deskizr.Host.TicketDesk.Client.Home;
using Deskizr.Host.TicketDesk.Client.Shared;
using Deskizr.Host.TicketDesk.Client.Shared.Services;
using Deskizr.Host.TicketDesk.Client.Tickets;
using Deskizr.Host.TicketDesk.Client.Users;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Refit;

namespace Deskizr.Host.TicketDesk.Client;

/// <summary>The JSON of every type that crosses the API, source-generated: each command, each DTO and the problem details of a failure. A type not listed here cannot be sent or read.</summary>
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase, PropertyNameCaseInsensitive = true)]
[JsonSerializable(typeof(ProblemDetails))]
[JsonSerializable(typeof(HostingDto))]
[JsonSerializable(typeof(SignIn))]
[JsonSerializable(typeof(SessionDto))]
[JsonSerializable(typeof(SignInOptionsDto))]
[JsonSerializable(typeof(CurrentUserDto))]
[JsonSerializable(typeof(ChangePassword))]
[JsonSerializable(typeof(EditProfile))]
[JsonSerializable(typeof(ProfileDto))]
[JsonSerializable(typeof(Register))]
[JsonSerializable(typeof(TagSuggestionDto[]))]
[JsonSerializable(typeof(TicketListDto))]
[JsonSerializable(typeof(FilterTicketList))]
[JsonSerializable(typeof(SortTicketList))]
[JsonSerializable(typeof(ProjectMenuDto))]
[JsonSerializable(typeof(ChangeProject))]
[JsonSerializable(typeof(TicketDto))]
[JsonSerializable(typeof(TicketSubscriptionDto))]
[JsonSerializable(typeof(NewTicketFormDto))]
[JsonSerializable(typeof(NewTicket))]
[JsonSerializable(typeof(CreatedTicketDto))]
[JsonSerializable(typeof(TicketActivityFormDto))]
[JsonSerializable(typeof(TicketActivityValues))]
[JsonSerializable(typeof(AttachmentUpload))]
[JsonSerializable(typeof(DeletePendingAttachment))]
[JsonSerializable(typeof(AttachmentInfoDto[]))]
[JsonSerializable(typeof(SearchResultsDto))]
[JsonSerializable(typeof(ProjectListItemDto[]))]
[JsonSerializable(typeof(ProjectForm))]
[JsonSerializable(typeof(ProjectEditDto))]
[JsonSerializable(typeof(ProjectSavedDto))]
[JsonSerializable(typeof(ReassignProject))]
[JsonSerializable(typeof(ProjectDeletedDto))]
[JsonSerializable(typeof(ApplicationSettingsForm))]
[JsonSerializable(typeof(ApplicationSettingsDto))]
[JsonSerializable(typeof(UserListDto))]
[JsonSerializable(typeof(UserEditDto))]
[JsonSerializable(typeof(UserAccountForm))]
[JsonSerializable(typeof(UserDeletedDto))]
[JsonSerializable(typeof(NotificationSettingsForm))]
[JsonSerializable(typeof(NotificationSettingsDto))]
[JsonSerializable(typeof(DeliveryProviderConfigurationDto))]
[JsonSerializable(typeof(DeliveryProviderForm))]
[JsonSerializable(typeof(DatabaseStateDto))]
[JsonSerializable(typeof(CreateDatabase))]
public sealed partial class ApiJsonContext : JsonSerializerContext;

public static class ClientRegistration
{
    /// <summary>The name of the API's HttpClient. A Refit client is added beside it with AddRefitGeneratedClient, the same base address and the same handler.</summary>
    public const string ApiClient = "Api";

    public static IServiceCollection AddClient(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var api = new Uri(configuration["Api:BaseAddress"]
            ?? throw new InvalidOperationException("Api:BaseAddress is not configured: set it in wwwroot/appsettings.json."));

        // Every request to the API carries the session: the cookie handler goes on every client.
        // Every request to the API carries the session and the visitor's culture: both handlers go on every client.
        services.AddTransient<CookieHandler>();
        services.AddTransient<CultureHandler>();
        services.AddHttpClient(ApiClient, client => client.BaseAddress = api).AddHttpMessageHandler<CookieHandler>().AddHttpMessageHandler<CultureHandler>();

        // The Refit clients (source-generated from the interfaces of Contracts, on the JSON context above), the service delegates
        // and the view models of each feature are registered here, in this order.
        services.AddRefitGeneratedClient<IHomeApi>(ApiJsonContext.Default).ConfigureHttpClient(client => client.BaseAddress = api)
            .AddHttpMessageHandler<CookieHandler>().AddHttpMessageHandler<CultureHandler>();

        services.AddSingleton(TicketDeskSettings.From(configuration));
        services.AddSingleton(TimeProvider.System);

        // The browser's document and the page before the current one: one each for the client's life, since the client reads the
        // culture cookie and starts following its navigations before its first page (Program.Main).
        services.AddSingleton<IBrowserDocument, BrowserDocument>();
        services.AddSingleton<NavigationReferrer>();

        services.AddRefitGeneratedClient<IAuthApi>(ApiJsonContext.Default).ConfigureHttpClient(client => client.BaseAddress = api)
            .AddHttpMessageHandler<CookieHandler>().AddHttpMessageHandler<CultureHandler>();

        services.AddRefitGeneratedClient<IAccountApi>(ApiJsonContext.Default).ConfigureHttpClient(client => client.BaseAddress = api)
            .AddHttpMessageHandler<CookieHandler>().AddHttpMessageHandler<CultureHandler>();

        services.AddRefitGeneratedClient<ITicketsApi>(ApiJsonContext.Default).ConfigureHttpClient(client => client.BaseAddress = api)
            .AddHttpMessageHandler<CookieHandler>().AddHttpMessageHandler<CultureHandler>();

        services.AddRefitGeneratedClient<INavigationApi>(ApiJsonContext.Default).ConfigureHttpClient(client => client.BaseAddress = api)
            .AddHttpMessageHandler<CookieHandler>().AddHttpMessageHandler<CultureHandler>();

        services.AddRefitGeneratedClient<ITicketApi>(ApiJsonContext.Default).ConfigureHttpClient(client => client.BaseAddress = api)
            .AddHttpMessageHandler<CookieHandler>().AddHttpMessageHandler<CultureHandler>();

        services.AddRefitGeneratedClient<IFileApi>(ApiJsonContext.Default).ConfigureHttpClient(client => client.BaseAddress = api)
            .AddHttpMessageHandler<CookieHandler>().AddHttpMessageHandler<CultureHandler>();

        services.AddRefitGeneratedClient<ISearchApi>(ApiJsonContext.Default).ConfigureHttpClient(client => client.BaseAddress = api)
            .AddHttpMessageHandler<CookieHandler>().AddHttpMessageHandler<CultureHandler>();

        services.AddRefitGeneratedClient<ISearchManagerApi>(ApiJsonContext.Default).ConfigureHttpClient(client => client.BaseAddress = api)
            .AddHttpMessageHandler<CookieHandler>().AddHttpMessageHandler<CultureHandler>();

        services.AddRefitGeneratedClient<IDataManagementApi>(ApiJsonContext.Default).ConfigureHttpClient(client => client.BaseAddress = api)
            .AddHttpMessageHandler<CookieHandler>().AddHttpMessageHandler<CultureHandler>();

        services.AddRefitGeneratedClient<IProjectSettingsApi>(ApiJsonContext.Default).ConfigureHttpClient(client => client.BaseAddress = api)
            .AddHttpMessageHandler<CookieHandler>().AddHttpMessageHandler<CultureHandler>();

        services.AddRefitGeneratedClient<IApplicationSettingsApi>(ApiJsonContext.Default).ConfigureHttpClient(client => client.BaseAddress = api)
            .AddHttpMessageHandler<CookieHandler>().AddHttpMessageHandler<CultureHandler>();

        services.AddRefitGeneratedClient<IUserAdministrationApi>(ApiJsonContext.Default).ConfigureHttpClient(client => client.BaseAddress = api)
            .AddHttpMessageHandler<CookieHandler>().AddHttpMessageHandler<CultureHandler>();

        services.AddRefitGeneratedClient<INotificationSettingsApi>(ApiJsonContext.Default).ConfigureHttpClient(client => client.BaseAddress = api)
            .AddHttpMessageHandler<CookieHandler>().AddHttpMessageHandler<CultureHandler>();

        services.AddRefitGeneratedClient<IFirstRunSetupApi>(ApiJsonContext.Default).ConfigureHttpClient(client => client.BaseAddress = api)
            .AddHttpMessageHandler<CookieHandler>().AddHttpMessageHandler<CultureHandler>();

        // The session token is one for the client's life: the cookie handler of every client reads it.
        services.AddSingleton<ISessionTokenStore, SessionTokenStore>();
        services.AddScoped<ICurrentUserService, CurrentUserService>();

        services.AddScoped<IHomeServiceDelegate, HomeServiceDelegate>();
        services.AddScoped<IAuthServiceDelegate, AuthServiceDelegate>();
        services.AddScoped<IAccountServiceDelegate, AccountServiceDelegate>();
        services.AddScoped<ITicketsServiceDelegate, TicketsServiceDelegate>();
        services.AddScoped<INavigationServiceDelegate, NavigationServiceDelegate>();
        services.AddScoped<ITicketServiceDelegate, TicketServiceDelegate>();
        services.AddScoped<ISearchServiceDelegate, SearchServiceDelegate>();
        services.AddScoped<ISearchManagerServiceDelegate, SearchManagerServiceDelegate>();
        services.AddScoped<IDataManagementServiceDelegate, DataManagementServiceDelegate>();
        services.AddScoped<IProjectSettingsServiceDelegate, ProjectSettingsServiceDelegate>();
        services.AddScoped<IAttachmentServiceDelegate>(provider => new AttachmentServiceDelegate(provider.GetRequiredService<IFileApi>(), api));

        services.AddScoped<ILayoutViewModel, LayoutViewModel>();
        services.AddScoped<ISignInViewModel, SignInViewModel>();
        services.AddScoped<IHomeViewModel, HomeViewModel>();
        services.AddScoped<ILanguageViewModel, LanguageViewModel>();
        services.AddScoped<IManageViewModel, ManageViewModel>();
        services.AddScoped<IChangePasswordViewModel, ChangePasswordViewModel>();
        services.AddScoped<IEditProfileViewModel, EditProfileViewModel>();
        services.AddScoped<IRegisterViewModel, RegisterViewModel>();
        services.AddScoped<ITicketCenterViewModel, TicketCenterViewModel>();
        services.AddScoped<IProjectMenuViewModel, ProjectMenuViewModel>();
        services.AddScoped<ITicketViewModel, TicketViewModel>();
        services.AddScoped<ITicketEditor, TicketEditor>();
        services.AddScoped<ICommentEditor, CommentEditor>();
        services.AddScoped<IAttachmentUploader, AttachmentUploader>();
        services.AddScoped<INewTicketViewModel, NewTicketViewModel>();
        services.AddScoped<ISearchViewModel, SearchViewModel>();
        services.AddScoped<ISearchManagerViewModel, SearchManagerViewModel>();
        services.AddScoped<IDataManagementViewModel, DataManagementViewModel>();
        services.AddScoped<IProjectListViewModel, ProjectListViewModel>();
        services.AddScoped<INewProjectViewModel, NewProjectViewModel>();
        services.AddScoped<IEditProjectViewModel, EditProjectViewModel>();
        services.AddScoped<IApplicationSettingsServiceDelegate, ApplicationSettingsServiceDelegate>();
        services.AddScoped<IApplicationSettingsEditor, ApplicationSettingsEditor>();
        services.AddScoped<IApplicationSettingsViewModel, ApplicationSettingsViewModel>();
        services.AddScoped<IUserAdministrationServiceDelegate, UserAdministrationServiceDelegate>();
        services.AddScoped<IUserListViewModel, UserListViewModel>();
        services.AddScoped<INewUserViewModel, NewUserViewModel>();
        services.AddScoped<IUserRolesEditor, UserRolesEditor>();
        services.AddScoped<IEditUserViewModel, EditUserViewModel>();
        services.AddScoped<INotificationSettingsServiceDelegate, NotificationSettingsServiceDelegate>();
        services.AddScoped<IFirstRunSetupServiceDelegate, FirstRunSetupServiceDelegate>();
        services.AddScoped<ISetupGateViewModel, SetupGateViewModel>();
        services.AddScoped<IFirstRunSetupViewModel, FirstRunSetupViewModel>();
        services.AddScoped<INotificationSettingsViewModel, NotificationSettingsViewModel>();
        services.AddScoped<IConfigureDeliveryProviderViewModel, ConfigureDeliveryProviderViewModel>();
        return services;
    }
}
