namespace InvoiceFlow.Api.Models;

public class Invoice
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string InvoiceNumber { get; set; } = default!;
    public string ClientName { get; set; } = default!;

    public DateOnly IssueDate { get; set; }
    public DateOnly DueDate { get; set; }

    public string Currency { get; set; } = "USD";

    public decimal Subtotal { get; set; }
    public decimal Tax { get; set; }
    public decimal Total { get; set; } // Subtotal + Tax

    public string Status { get; set; } = "draft"; // draft|sent|paid|overdue|void
    public string? Notes { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
