using MediatR;
using Payment.Api.Features.Shared;
using Payment.Api.Infrastructure.Repositories;

namespace Payment.Api.Features.ListInvoices;

/// <summary>
/// Read-only invoice list with filters, sorting and paging.
/// </summary>
public sealed class ListInvoicesHandler: IRequestHandler<ListInvoicesQuery, PagedResult<InvoiceListItemDto>>
{
    private readonly IInvoiceReadRepository _read;
    public ListInvoicesHandler(IInvoiceReadRepository read)
    {
        _read = read;
    }

    public Task<PagedResult<InvoiceListItemDto>> Handle(ListInvoicesQuery q, CancellationToken ct)
    {
        return _read.SearchAsync(
            q.PatientId, q.Status, q.FromUtc, q.ToUtc,
            q.Q, q.Filters, q.SortBy, q.SortDir, q.Page, q.Size, ct);
    }
}