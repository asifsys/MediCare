using MediatR;
using Payment.Api.Features.Shared;

namespace Payment.Api.Features.ListInvoices;

/// <summary>
/// Filter, sort and paging options for the invoice list.
/// </summary>
public sealed record ListInvoicesQuery(  Guid? PatientId, string? Status, DateTime? FromUtc, DateTime? ToUtc,
                                        int Page, int Size, string? SortBy, string SortDir,
                                        string? Q, Dictionary<string, string>? Filters)
                                        : IRequest<PagedResult<InvoiceListItemDto>>;