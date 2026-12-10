# Database changes

## Summary

| Change | Why |
|---|---|
| Each service uses its own database (was: all eight on `MediCare`) | Shared database -> table/migration-history/outbox collisions; services without migrations never got tables |
| New database `MediCare_Examination` | Examination workflow |
| Appointment, Notification, Report, Telemedicine, Examination create tables on first start (`EnsureCreated`) when they have no migrations | They had no migrations, so their databases stayed empty |
| Guid primary keys declared application-assigned in Doctor, Patient, Appointment, Report (model metadata only) | New child rows were updated instead of inserted (HTTP 500) |
| New `QA` row in Identity `Roles` (seeded automatically) | Fourth role |

No existing table or column was altered, so no SQL script is required for the existing databases. Identity's
seeder inserts the `QA` role (and, in Development, the QA user) the next time the service starts.

## Databases

`MediCare_Identity`, `MediCare_Patient`, `MediCare_Doctor`, `MediCare_Appointment`, `MediCare_Payment`,
`MediCare_Report`, `MediCare_Notification`, `MediCare_Telemed`, `MediCare_Examination`
(connection strings in each service's `appsettings.json`; server name unchanged).

**Your existing data lives in `MediCare` and is left untouched.** The new databases start empty (the Identity
seeder recreates the admin). If you must keep users/doctors/patients, copy those tables across by hand, or simply
register again - this is a development setup. Delete the old `MediCare` database when you no longer need it.

## MediCare_Examination

`Examinations` (one row per appointment examined)

| Column(s) | Notes |
|---|---|
| Id (PK, app-assigned Guid), ReportNumber (unique when not null) | `EXM-yyyyMM-XXXXXX`, issued at finalisation |
| AppointmentId (**unique**), PatientId, PatientName, DoctorId, DoctorName | ids are *login* (user) ids, as in the appointment; names are snapshots |
| Mode (Physical/Virtual), Status | stored as text |
| AppointmentScheduledAtUtc, StartedAtUtc, EndedAtUtc, DurationMinutes | time taken |
| ChiefComplaint, HistoryOfPresentIllness, vitals (BloodPressureSystolic/Diastolic, HeartRate, RespiratoryRate, TemperatureCelsius, OxygenSaturation, WeightKg, HeightCm), PhysicalFindings, Diagnosis, TreatmentPlan, FinalSuggestion, RevisitRequired, RevisitDate, FollowUpNotes | clinical content |
| QaReviewerId/Name, QaReviewedAtUtc, QaComments, Qa*Verified (4 flags) | QA cross-check |
| AmountDue, AmountPaid, PaymentMethod, PaymentReference, PaidAtUtc, PaymentRecordedBy, FinalizedAtUtc | payment |
| CreatedAtUtc, UpdatedAtUtc, RowVersion | concurrency token |

Indexes: unique `AppointmentId`; `(DoctorId, StartedAtUtc)` for the monthly report; `Status`; `PatientId`;
unique filtered `ReportNumber`.

`ExaminationStatusLogs`: Id, ExaminationId (FK, cascade), FromStatus, ToStatus, ActorId, ActorName, ActorRole,
Note, AtUtc. Index on ExaminationId.

## If you add EF migrations later

For a service that now relies on `EnsureCreated`, drop its database once before the first `dotnet ef migrations add`
+ run: a database made by `EnsureCreated` has no migration history, so `Migrate()` would try to create existing
tables.
