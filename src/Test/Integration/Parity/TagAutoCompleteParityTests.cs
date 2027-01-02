using Microsoft.Data.SqlClient;
using Microsoft.Playwright;
using Shouldly;

namespace Deskizr.Test.Integration.Parity;

/// <summary>
/// Roadmap item P-007: the tag auto-complete the tag picker asks while a user types. Original:
/// <c>TicketDesk.Web.Client/Controllers/AutoCompleteController.cs:20-49</c>: for the ticket users (internal, help desk, administrators)
/// the distinct tag names that start with the term, at most 10, as <c>[{"id":…,"text":…}]</c>. The request is made from a page
/// signed in in the browser, so it carries that user's session; the original answers at <c>/auto-complete/tag-list</c>, the port's API
/// at <c>/api/auto-complete/tag-list</c> (DEV-1: the API's routes are its own, under <c>/api/</c>); the answer is compared the same.
/// The tags the tests read are added with the same SQL on both and removed afterwards.
/// </summary>
[Collection(ParityGroup.Name)]
public sealed class TagAutoCompleteParityTests(ParityFixture fixture) : IAsyncLifetime
{
    private const string DemoPassword = "123456";

    public Task InitializeAsync() => ExecuteAsync(
        """
        INSERT INTO dbo.TicketTags (TagName, TicketId) VALUES
            (N'p007-k', 1), (N'p007-b', 1), (N'p007-a', 2), (N'p007-c', 2), (N'p007-d', 3), (N'p007-e', 3), (N'p007-f', 4), (N'p007-g', 4),
            (N'p007-h', 5), (N'p007-i', 5), (N'p007-j', 6), (N'P007-L', 6), (N'p007-b', 7), (N'p0%7x', 7), (N'p0_7y', 8), (N'p0[7z', 8),
            (N'zz p007', 9);
        """);

    public async Task DisposeAsync()
    {
        await fixture.ClosePagesAsync();
        await ExecuteAsync("DELETE FROM dbo.TicketTags WHERE TagName LIKE N'p0%' OR TagName = N'zz p007';");
    }

    /// <summary>
    /// The names that start with the term, whatever its case, with no wildcard in it, each name once, in the database's order, at
    /// most 10; an empty term matches every name; no term matches none.
    /// </summary>
    [Theory]
    [Trait("Item", "P-007")]
    [InlineData("p007-b", new[] { "p007-b" })]
    [InlineData("P007", new[] { "p007-a", "p007-b", "p007-c", "p007-d", "p007-e", "p007-f", "p007-g", "p007-h", "p007-i", "p007-j" })]
    [InlineData("p0", new[] { "p0%7x", "p0[7z", "p0_7y", "p007-a", "p007-b", "p007-c", "p007-d", "p007-e", "p007-f", "p007-g" })]
    [InlineData("p0%", new[] { "p0%7x" })]
    [InlineData("p0_", new[] { "p0_7y" })]
    [InlineData("p0[", new[] { "p0[7z" })]
    [InlineData("zz", new[] { "zz p007" })]
    [InlineData(" p0", new string[0])]
    [InlineData("nomatch", new string[0])]
    [InlineData("", new[] { "moretest", "p0%7x", "p0[7z", "p0_7y", "p007-a", "p007-b", "p007-c", "p007-d", "p007-e", "p007-f" })]
    [InlineData(null, new string[0])]
    public async Task The_tag_list_has_the_distinct_names_that_start_with_the_term_at_most_ten(string? term, string[] expected)
    {
        var page = await SignedInPageAsync("staff@example.com");

        var response = await page.APIRequest.GetAsync(TagListUrl(term));

        response.Status.ShouldBe(200);
        response.Headers["content-type"].ShouldStartWith("application/json");
        var tags = await response.JsonAsync();
        tags!.Value.EnumerateArray().Select(tag => tag.GetProperty("id").GetString() + "|" + tag.GetProperty("text").GetString())
            .ShouldBe(expected.Select(name => name + "|" + name));
    }

    [Theory]
    [Trait("Item", "P-007")]
    [InlineData("user@example.com")]
    [InlineData("admin@example.com")]
    public async Task Every_ticket_user_gets_the_tag_list(string userName)
    {
        var page = await SignedInPageAsync(userName);

        var response = await page.APIRequest.GetAsync(TagListUrl("p007-b"));

        response.Status.ShouldBe(200);
        (await response.TextAsync()).ShouldBe("""[{"id":"p007-b","text":"p007-b"}]""");
    }

    private string TagListUrl(string? term)
    {
        var address = fixture.Application == ParityApplication.Original
            ? new Uri(fixture.BaseUrl, "auto-complete/tag-list").ToString()
            : "https://localhost:7028/api/auto-complete/tag-list";
        return term is null ? address : address + "?term=" + Uri.EscapeDataString(term);
    }

    /// <summary>A page signed in as <paramref name="userName"/> (password 123456), waited for until the account menu names the user.</summary>
    private async Task<IPage> SignedInPageAsync(string userName)
    {
        var page = await fixture.NewPageAsync();
        await page.GotoAsync("user/sign-in");
        await page.Locator(fixture.Selectors.SignInUserNameOrEmail).FillAsync(userName);
        await page.Locator(fixture.Selectors.SignInPassword).FillAsync(DemoPassword);
        await page.Locator(fixture.Selectors.SignInSubmit).ClickAsync();
        await Assertions.Expect(page).ToHaveURLAsync(fixture.BaseUrl.ToString());
        await Assertions.Expect(page.Locator(fixture.Selectors.UserMenuToggle)).ToBeVisibleAsync();
        return page;
    }

    private async Task ExecuteAsync(string sql, params (string Name, string Value)[] parameters)
    {
        await using var connection = new SqlConnection(fixture.DatabaseConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        await command.ExecuteNonQueryAsync();
    }
}
