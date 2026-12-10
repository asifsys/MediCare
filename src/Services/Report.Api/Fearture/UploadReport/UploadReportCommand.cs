using MediatR;
using Report.Api.Domain;

namespace Report.Api.Features.UploadReport;

/// <summary>
/// Request to upload a report: its metadata plus the file stream.
/// </summary>
public sealed record UploadReportCommand(
    Guid PatientId,
    Guid DoctorId,
    Guid? AppointmentId,
    ReportType Type,
    string Title,
    string? Summary,
    bool IsConfidential,
    Stream FileStream,
    string FileName,
    string MimeType,
    long SizeBytes) : IRequest<Guid>;