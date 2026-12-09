using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using StsServiceDesk.Domain;

namespace StsServiceDesk.Api.IntegrationTests;

[Collection(IntegrationTest.Collection)]
public sealed class DeskEndpointTests
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _client;

    static DeskEndpointTests()
    {
        JsonOptions.Converters.Add(new JsonStringEnumConverter());
    }

    public DeskEndpointTests(SqlServerFixture fixture)
    {
        _client = fixture.Factory.CreateClient();
    }

    [Fact]
    public async Task Coordinator_can_open_a_work_order()
    {
        await SignInAsync(DemoAccounts.CoordinatorEmail);
        var (siteId, equipmentId) = await FirstEquipmentAsync();

        var response = await _client.PostAsJsonAsync("/api/v1/work-orders", new
        {
            siteId,
            equipmentId,
            title = "Focus drift on the evening show",
            priority = "High",
        }, JsonOptions);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        Assert.Contains("/api/v1/work-orders/", response.Headers.Location!.OriginalString, StringComparison.Ordinal);
        var body = await response.Content.ReadFromJsonAsync<WorkOrderBody>(JsonOptions);
        Assert.Equal("Focus drift on the evening show", body!.Title);
        Assert.Equal("Open", body.Status);
    }

    [Fact]
    public async Task Manager_can_approve_a_draft_quote()
    {
        await SignInAsync(DemoAccounts.ManagerEmail);
        var quote = await CreateDraftQuoteAsync();

        var response = await _client.PostAsJsonAsync($"/api/v1/quotes/{quote.Id}/approve", new
        {
            rowVersion = quote.RowVersion,
        }, JsonOptions);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var approved = await response.Content.ReadFromJsonAsync<QuoteBody>(JsonOptions);
        Assert.Equal("Approved", approved!.Status);
        Assert.NotNull(approved.ApprovedAt);
    }

    [Fact]
    public async Task Sending_a_draft_is_a_conflict()
    {
        await SignInAsync(DemoAccounts.ManagerEmail);
        var quote = await CreateDraftQuoteAsync();

        var response = await _client.PostAsJsonAsync($"/api/v1/quotes/{quote.Id}/send", new
        {
            rowVersion = quote.RowVersion,
        }, JsonOptions);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemBody>(JsonOptions);
        Assert.Equal(409, problem!.Status);
        Assert.Contains("Draft", problem.Detail, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Missing_token_is_unauthorized()
    {
        // The factory client talks to the in-memory test server. A new HttpClient would hit a real port.
        var response = await _client.GetAsync("/api/v1/work-orders");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Coordinator_cannot_approve_a_quote()
    {
        await SignInAsync(DemoAccounts.CoordinatorEmail);
        var quote = await CreateDraftQuoteAsync();

        var response = await _client.PostAsJsonAsync($"/api/v1/quotes/{quote.Id}/approve", new
        {
            rowVersion = quote.RowVersion,
        }, JsonOptions);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Unknown_work_order_is_not_found()
    {
        await SignInAsync(DemoAccounts.CoordinatorEmail);
        var response = await _client.GetAsync($"/api/v1/work-orders/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Blank_title_is_a_validation_error()
    {
        await SignInAsync(DemoAccounts.CoordinatorEmail);
        var (siteId, equipmentId) = await FirstEquipmentAsync();

        var response = await _client.PostAsJsonAsync("/api/v1/work-orders", new
        {
            siteId,
            equipmentId,
            title = "",
            priority = "Normal",
        }, JsonOptions);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Technician_sees_only_assigned_work_orders()
    {
        await SignInAsync(DemoAccounts.TechnicianEmail);
        var me = await _client.GetFromJsonAsync<UserBody>("/api/v1/me", JsonOptions);
        var page = await _client.GetFromJsonAsync<WorkOrderPage>("/api/v1/work-orders?pageSize=100", JsonOptions);

        Assert.NotEmpty(page!.Items);
        Assert.All(page.Items, item => Assert.Equal(me!.Id, item.TechnicianId));
    }

    private async Task SignInAsync(string email)
    {
        var response = await _client.PostAsJsonAsync("/api/v1/auth/demo-token", new
        {
            email,
            password = DemoAccounts.Password,
        }, JsonOptions);
        response.EnsureSuccessStatusCode();
        var login = await response.Content.ReadFromJsonAsync<LoginBody>(JsonOptions);
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login!.AccessToken);
    }

    private async Task<(Guid SiteId, Guid EquipmentId)> FirstEquipmentAsync()
    {
        var sites = await _client.GetFromJsonAsync<List<SiteBody>>("/api/v1/sites", JsonOptions);
        var siteId = sites![0].Id;
        var equipment = await _client.GetFromJsonAsync<List<EquipmentBody>>($"/api/v1/sites/{siteId}/equipment", JsonOptions);
        return (siteId, equipment![0].Id);
    }

    private async Task<QuoteBody> CreateDraftQuoteAsync()
    {
        var (siteId, _) = await FirstEquipmentAsync();
        var response = await _client.PostAsJsonAsync("/api/v1/quotes", new
        {
            siteId,
            notes = "Integration draft",
            lines = new[]
            {
                new { kind = "Part", description = "Lamp kit", quantity = 1, unitPrice = 840.00m },
            },
        }, JsonOptions);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<QuoteBody>(JsonOptions))!;
    }

    private sealed record LoginBody(string AccessToken);
    private sealed record UserBody(Guid Id, string Role);
    private sealed record SiteBody(Guid Id, string Name);
    private sealed record EquipmentBody(Guid Id);
    private sealed record WorkOrderBody(string Title, string Status);
    private sealed record WorkOrderItem(Guid? TechnicianId);
    private sealed record WorkOrderPage(List<WorkOrderItem> Items);
    private sealed record QuoteBody(Guid Id, string Status, string RowVersion, DateTimeOffset? ApprovedAt);
    private sealed record ProblemBody(int Status, string? Detail);
}
