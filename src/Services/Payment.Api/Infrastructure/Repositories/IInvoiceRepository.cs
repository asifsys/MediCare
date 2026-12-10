using Payment.Api.Domain;

namespace Payment.Api.Infrastructure.Repositories;

/// <summary>
/// Contract for loading and saving invoice aggregates.
/// </summary>
public interface IInvoiceRepository
{
    Task<InvoiceRecord?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<InvoiceRecord?> GetByAppointmentAsync(Guid appointmentId, CancellationToken ct = default);
    Task AddAsync(InvoiceRecord invoice, CancellationToken ct = default);
    void Update(InvoiceRecord invoice);
}