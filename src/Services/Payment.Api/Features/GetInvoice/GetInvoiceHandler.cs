using MediatR;
using MediCare.Common.Exceptions;
using Payment.Api.Features.Shared;
using Payment.Api.Infrastructure.Repositories;

namespace Payment.Api.Features.GetInvoice;

/// <summary>
/// Read-only: returns one invoice with its payment attempts, or not-found.
/// </summary>
public sealed class GetInvoiceHandler : IRequestHandler<GetInvoiceQuery, InvoiceDetailDto>
{
    private readonly IInvoiceReadRepository _read;
    public GetInvoiceHandler(IInvoiceReadRepository read)
    {
        _read = read;
    }

    public async Task<InvoiceDetailDto> Handle(GetInvoiceQuery q, CancellationToken ct)
    {
        return await _read.GetDetailAsync(q.Id, ct)
            ?? throw new NotFoundException("Invoice", q.Id);
    }
}