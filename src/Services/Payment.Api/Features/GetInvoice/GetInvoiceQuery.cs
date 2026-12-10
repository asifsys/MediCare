using MediatR;
using Payment.Api.Features.Shared;

namespace Payment.Api.Features.GetInvoice;

/// <summary>
/// Query for a single invoice.
/// </summary>
public sealed record GetInvoiceQuery(Guid Id) : IRequest<InvoiceDetailDto>;