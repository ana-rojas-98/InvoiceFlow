using InvoiceFlow.Api.Contracts;
using InvoiceFlow.Api.Data;
using InvoiceFlow.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace InvoiceFlow.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class InvoicesController : ControllerBase
{
    private readonly AppDbContext _db;

    public InvoicesController(AppDbContext db)
    {
        _db = db;
    }

    [HttpGet("health")]
    public IActionResult Health() => Ok(new { status = "ok" });

    // POST: api/invoices
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] InvoiceCreateRequest req)
    {
        var error = ValidateCreate(req);
        if (error is not null) return BadRequest(new { error });

        var status = NormalizeStatus(req.Status) ?? "draft";
        if (!IsValidStatus(status)) return BadRequest(new { error = "Invalid status" });

        var entity = new Invoice
        {
            InvoiceNumber = req.InvoiceNumber.Trim(),
            ClientName = req.ClientName.Trim(),
            IssueDate = req.IssueDate,
            DueDate = req.DueDate,
            Currency = (req.Currency ?? "USD").Trim().ToUpperInvariant(),
            Subtotal = req.Subtotal,
            Tax = req.Tax,
            Total = req.Subtotal + req.Tax,
            Status = status,
            Notes = req.Notes?.Trim()
        };

        _db.Invoices.Add(entity);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return Conflict(new { error = "InvoiceNumber must be unique" });
        }

        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, entity);
    }

    // GET: api/invoices?status=&q=&from=&to=&page=&pageSize=
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string? status,
        [FromQuery] string? q,
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        if (!string.IsNullOrWhiteSpace(status))
        {
            var s = NormalizeStatus(status);
            if (s is null || !IsValidStatus(s)) return BadRequest(new { error = "Invalid status" });
        }

        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.Invoices.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
        {
            var s = NormalizeStatus(status)!;
            query = query.Where(i => i.Status == s);
        }

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim().ToLowerInvariant();
            query = query.Where(i =>
                i.InvoiceNumber.ToLower().Contains(term) ||
                i.ClientName.ToLower().Contains(term));
        }

        if (from is not null) query = query.Where(i => i.IssueDate >= from);
        if (to is not null) query = query.Where(i => i.IssueDate <= to);

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(i => i.CreatedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return Ok(new { total, page, pageSize, items });
    }

    // GET: api/invoices/{id}
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById([FromRoute] Guid id)
    {
        var item = await _db.Invoices.AsNoTracking().FirstOrDefaultAsync(i => i.Id == id);
        return item is null ? NotFound() : Ok(item);
    }

    // PATCH: api/invoices/{id}
    [HttpPatch("{id:guid}")]
    public async Task<IActionResult> Update([FromRoute] Guid id, [FromBody] InvoiceUpdateRequest req)
    {
        var item = await _db.Invoices.FirstOrDefaultAsync(i => i.Id == id);
        if (item is null) return NotFound();

        if (req.InvoiceNumber is not null) item.InvoiceNumber = req.InvoiceNumber.Trim();
        if (req.ClientName is not null) item.ClientName = req.ClientName.Trim();
        if (req.IssueDate is not null) item.IssueDate = req.IssueDate.Value;
        if (req.DueDate is not null) item.DueDate = req.DueDate.Value;
        if (req.Currency is not null) item.Currency = req.Currency.Trim().ToUpperInvariant();
        if (req.Notes is not null) item.Notes = req.Notes.Trim();

        if (req.Subtotal is not null)
        {
            if (req.Subtotal.Value < 0) return BadRequest(new { error = "Subtotal must be >= 0" });
            item.Subtotal = req.Subtotal.Value;
        }

        if (req.Tax is not null)
        {
            if (req.Tax.Value < 0) return BadRequest(new { error = "Tax must be >= 0" });
            item.Tax = req.Tax.Value;
        }

        if (req.Status is not null)
        {
            var s = NormalizeStatus(req.Status);
            if (s is null || !IsValidStatus(s)) return BadRequest(new { error = "Invalid status" });
            item.Status = s;
        }

        // Final validations
        if (string.IsNullOrWhiteSpace(item.InvoiceNumber) || string.IsNullOrWhiteSpace(item.ClientName))
            return BadRequest(new { error = "InvoiceNumber and ClientName are required" });

        if (item.DueDate < item.IssueDate)
            return BadRequest(new { error = "DueDate must be on or after IssueDate" });

        item.Total = item.Subtotal + item.Tax;

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return Conflict(new { error = "InvoiceNumber must be unique" });
        }

        return Ok(item);
    }

    // DELETE: api/invoices/{id}
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete([FromRoute] Guid id)
    {
        var item = await _db.Invoices.FirstOrDefaultAsync(i => i.Id == id);
        if (item is null) return NotFound();

        _db.Invoices.Remove(item);
        await _db.SaveChangesAsync();
        return NoContent();
    }

    private static string? ValidateCreate(InvoiceCreateRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.InvoiceNumber) || string.IsNullOrWhiteSpace(req.ClientName))
            return "InvoiceNumber and ClientName are required";

        if (req.DueDate < req.IssueDate)
            return "DueDate must be on or after IssueDate";

        if (req.Subtotal < 0 || req.Tax < 0)
            return "Subtotal and Tax must be >= 0";

        return null;
    }

    private static string? NormalizeStatus(string? input)
        => string.IsNullOrWhiteSpace(input) ? null : input.Trim().ToLowerInvariant();

    private static bool IsValidStatus(string s)
        => s is "draft" or "sent" or "paid" or "overdue" or "void";
}
