namespace InvoiceFlow.Api.Contracts;

public record InvoiceUpdateRequest(
    string? InvoiceNumber,
    string? ClientName,
    DateOnly? IssueDate,
    DateOnly? DueDate,
    string? Currency,
    decimal? Subtotal,
    decimal? Tax,
    string? Status,
    string? Notes
);
