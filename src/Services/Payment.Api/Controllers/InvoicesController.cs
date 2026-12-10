using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Payment.Api.Features.GetInvoice;
using Payment.Api.Features.ListInvoices;
using Payment.Api.Features.ProcessPayment;
using Payment.Api.Features.RefundPayment;

namespace Payment.Api.Controllers;

/// <summary>
/// HTTP surface for invoices and payments. Patients can list invoices and pay; only admins can refund. The
/// controller identifies the caller and passes the request on; payment rules live in the handlers and the
/// gateway class.
/// </summary>
[ApiController]
[Route("api/payments")]
[Authorize]
public class InvoicesController : ControllerBase
{
    private readonly IMediator _mediator;
    public InvoicesController(IMediator m)
    {
        _mediator = m;
    }

    private Guid CurrentUserId
    {
        get
        {
            return Guid.Parse(User.FindFirstValue("sub")!);
        }
    }
    private string CurrentRole
    {
        get
        {
            return User.FindFirstValue(ClaimTypes.Role) ?? "Patient";
        }
    }

    /// <summary>
    /// Returns one invoice. NOTE: it requires a login but does not check that the invoice belongs to the
    /// caller.
    /// </summary>
    [HttpGet("invoices/{id:guid}")]
    public async Task<IActionResult> GetInvoice(Guid id, CancellationToken ct)
    {
        return Ok(await _mediator.Send(new GetInvoiceQuery(id), ct));
    }

    /// <summary>
    /// Lists invoices. Patients are forced to see only their own; staff can filter by patient.
    /// </summary>
    [HttpGet("invoices")]
    public async Task<IActionResult> List(
        [FromQuery] Guid? patientId = null,
        [FromQuery] string? status = null,
        [FromQuery] DateTime? fromUtc = null,
        [FromQuery] DateTime? toUtc = null,
        [FromQuery] int page = 1,
        [FromQuery] int size = 20,
        [FromQuery] string? sortBy = null,
        [FromQuery] string sortDir = "desc",
        [FromQuery] string? q = null,
        [FromQuery] string? filters = null,
        CancellationToken ct = default)
    {
        // Patient sees only own invoices
        // A patient's filter is overwritten with their own id, so they cannot list other people's invoices by
        // passing a patientId.
        if (CurrentRole == "Patient") patientId = CurrentUserId;

        // The grid sends column filters as a JSON string in the query. Parse it safely and answer 400 for bad
        // JSON instead of failing with a 500.
        Dictionary<string, string>? parsed = null;
        if (!string.IsNullOrWhiteSpace(filters))
        {
            try { parsed = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(filters); }
            catch { return BadRequest(new { error = "Invalid filters JSON." }); }
        }

        return Ok(await _mediator.Send(new ListInvoicesQuery(
            patientId, status, fromUtc, toUtc, page, size, sortBy, sortDir, q, parsed), ct));
    }

    /// <summary>
    /// Starts paying an invoice. The Idempotency-Key header lets the client retry safely. NOTE: it does not
    /// check that the invoice belongs to the caller.
    /// </summary>
    [HttpPost("intents")]
    [Authorize(Roles = "Patient,Admin")]
    public async Task<IActionResult> ProcessPayment(
        [FromBody] ProcessPaymentBody body, CancellationToken ct)
    {
        // The client should send an Idempotency-Key so retries do not charge twice. If it sends none, a
        // random key is generated, which disables that protection.
        var idemKey = Request.Headers["Idempotency-Key"].FirstOrDefault()
            ?? Guid.NewGuid().ToString("N");

        var result = await _mediator.Send(
            new ProcessPaymentCommand(body.InvoiceId, idemKey), ct);
        return Ok(result);
    }

    /// <summary>
    /// Admin-only refund of a payment.
    /// </summary>
    [HttpPost("{id:guid}/refund")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Refund(
        Guid id, [FromBody] RefundBody body, CancellationToken ct)
    {
        await _mediator.Send(new RefundPaymentCommand(id, body.Amount, body.Reason), ct);
        return NoContent();
    }
}

/// <summary>
/// Request body for paying: which invoice to pay.
/// </summary>
public sealed record ProcessPaymentBody(Guid InvoiceId);
/// <summary>
/// Request body for a refund: an optional partial amount (empty means the full amount) and the reason.
/// </summary>
public sealed record RefundBody(decimal? Amount, string Reason);