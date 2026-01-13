using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace InvoiceFlow.Tests;

public class InvoicesApiTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client;

    public InvoicesApiTests(ApiFactory factory) => _client = factory.CreateClient();

    [Fact]
    public async Task CreateInvoice_ThenGetById_ReturnsOk()
    {
        var payload = new
        {
            invoiceNumber = "INV-TEST-0001",
            clientName = "ACME Corp",
            issueDate = "2026-01-13",
            dueDate = "2026-02-12",
            currency = "USD",
            subtotal = 1000.00,
            tax = 190.00,
            status = "draft",
            notes = "integration test"
        };

        var create = await _client.PostAsJsonAsync("/api/invoices", payload);
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);

        var created = await create.Content.ReadFromJsonAsync<InvoiceDto>();
        Assert.NotNull(created);

        var get = await _client.GetAsync($"/api/invoices/{created!.Id}");
        Assert.Equal(HttpStatusCode.OK, get.StatusCode);
    }

    [Fact]
    public async Task InvoiceNumber_MustBeUnique()
    {
        var payload = new
        {
            invoiceNumber = "INV-UNIQUE-1",
            clientName = "Client A",
            issueDate = "2026-01-13",
            dueDate = "2026-01-13",
            currency = "USD",
            subtotal = 10.0,
            tax = 1.0,
            status = "draft",
            notes = "test"
        };

        var r1 = await _client.PostAsJsonAsync("/api/invoices", payload);
        Assert.Equal(HttpStatusCode.Created, r1.StatusCode);

        var r2 = await _client.PostAsJsonAsync("/api/invoices", payload);
        Assert.Equal(HttpStatusCode.Conflict, r2.StatusCode);
    }

    private sealed class InvoiceDto
    {
        public Guid Id { get; set; }
    }

    [Fact]
    public async Task DueDate_Before_IssueDate_ReturnsBadRequest()
    {
        var payload = new
        {
            invoiceNumber = "INV-BAD-DATE",
            clientName = "Client",
            issueDate = "2026-01-13",
            dueDate = "2026-01-12",
            currency = "USD",
            subtotal = 10.0,
            tax = 1.0,
            status = "draft",
            notes = "test"
        };

        var resp = await _client.PostAsJsonAsync("/api/invoices", payload);
        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
    }

}


