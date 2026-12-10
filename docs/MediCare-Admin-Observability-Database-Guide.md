# MediCare — Admin, tracing, database mapping and flow guide

This document describes the changes added in the admin/observability update. The UI calls the API Gateway; the gateway forwards requests to the microservice that owns the data.

## 1. Local administrator login

In Development only, `Identity.Api` seeds a local admin account if it does not already exist.

- Email: `admin@medicare.local`
- Password: `ChangeThis_Admin_2026!`

These credentials are for local development only. Change `AdminSeed:Password` in local configuration before use and never use this password in production. The seeder does not create a predictable administrator outside the Development environment. If an account with that email already exists, the seeder does not overwrite its password or role.

On startup, Identity applies EF Core migrations, ensures the Patient/Doctor/Admin roles exist, then seeds the development admin if configured. Public registration always creates a Patient account; users cannot choose Admin or Doctor from the registration payload.

## 2. Admin pages and permissions

- `/Admin` — user account, patient profile, and doctor profile lists with View/Edit actions.
- `/Admin/Logs` — correlation-ID troubleshooting steps and a shortcut to the local Seq UI.
- User account editing uses `GET/PUT /api/admin/users` and is protected by `[Authorize(Roles = "Admin")]`.
- Patient profile viewing/editing uses the Patient service routes. The Patient service permits Admin/Doctor staff access, and patients are restricted to their own profile.
- Doctor directory reading uses `GET /api/doctors`; admin profile editing uses `PUT /api/doctors/{id}`.
- Doctor create/update is Admin-only because the current update command includes a verification flag and does not yet enforce doctor-profile ownership. Availability endpoints retain their existing Doctor/Admin policy; add ownership checks before production use.

The UI's role check is for navigation/usability only. API authorization is the security boundary. Never rely on hiding a link as authorization.

## 3. Request trace / correlation ID workflow

1. The browser API client sends `X-Correlation-Id` with each request.
2. The Gateway CORS policy exposes `X-Correlation-Id` to browser code.
3. Services with `UseCorrelationId()` reuse the supplied ID (or create one), echo it in the response header and include it in the logging scope.
4. On HTTP 5xx, the browser console logs the method, route, status, response and correlation ID. The toast shows the reference ID where available.
5. Open DevTools → Network → failed request → Response Headers and copy `X-Correlation-Id`.
6. Open `/Admin/Logs`, then open Seq at `http://localhost:5341` and search for that ID. If Seq is not running, use the API service terminal logs. Correlate by timestamp and service name (for example `Doctor.Api`).

A correlation ID identifies a request; it does not itself contain the exception. Logs must be enabled and the relevant service must be running. The page does not expose raw server logs to the browser.

## 4. Data flow

```text
Browser (MediCare.Web)
  |  JWT Authorization + X-Correlation-Id
  v
API Gateway :7201 (YARP)
  |-- /api/auth/* and /api/admin/users/* --> Identity.Api :7101 --> MediCare identity database
  |-- /api/patients/* --------------------> Patient.Api  :7102 --> patient database
  |-- /api/doctors/* ---------------------> Doctor.Api   :7103 --> doctor database
  |-- /api/appointments/* ----------------> Appointment.Api :7104
  |-- /api/payments/* --------------------> Payment.Api :7105
  |-- /api/reports/* ---------------------> Report.Api :7106
  |-- /api/notifications/* and hub -------> Notification.Api :7107
  `-- /api/telemed/* and hub -------------> Telemedicine.Api :7108
```

The browser does not query SQL Server directly. Each microservice owns its database and its mapping/migrations. Cross-service relationships use IDs and APIs/events; avoid cross-database foreign keys.

## 5. EF Core mapping and indexes

### Identity database

- `Users.Email`: normalized lowercase, max 320, unique index `IX_Users_Email`.
- `Users.RoleId`: indexed FK to `Roles`; delete behavior is Restrict so a role cannot be deleted while users reference it.
- `Roles.Name`: max 50, unique index `IX_Roles_Name`.
- `Users.PasswordHash`: max 200; password hash is never returned by the admin API.
- `FullName`: max 200; role description max 300.

Migration: `20261025000000_AdminAndIdentityIndexes`.

### Doctor database

- `Doctors.UserId`: unique — one doctor profile per identity account.
- `Doctors.LicenseNumber`: unique.
- `Doctors.ConsultationFee`: decimal(18,2), with an index for fee sorting/filtering.
- `Doctors(IsVerified, Rating)`: composite index for common verification/rating directory queries.
- `DoctorSpecialties(DoctorId, SpecialtyId)`: unique composite index prevents duplicate specialty assignments.
- `DoctorSpecialties.SpecialtyId`: index supports reverse specialty lookup.
- `AvailabilitySlots(DoctorId, DayOfWeek, IsActive)`: composite index supports schedule queries.
- RowVersion columns provide optimistic concurrency on aggregate entities.

Migration: `20261025000000_DirectoryIndexes`.

### Patient database

The mapping has a unique `Patients.UserId` index, `Patients.CreatedAt` for the default newest-first staff directory ordering, and patient-key indexes on medical history/allergy child tables. Sensitive patient detail is excluded from list DTOs and returned only from authorized detail endpoints. Migration: `20261025000000_PatientDirectoryIndexes`.

### Indexing notes

Indexes improve equality, join, sorting and some filtering operations but add storage and write overhead. The doctor/patient directory uses `LIKE '%term%'`; a conventional B-tree index generally cannot accelerate a leading-wildcard search. For a large production dataset, consider SQL Server full-text search and verify choices with actual execution plans and query statistics.

Before applying unique indexes to an existing database, check for duplicate values:

```sql
SELECT LOWER(Email) AS NormalizedEmail, COUNT(*) AS Cnt
FROM dbo.Users
GROUP BY LOWER(Email)
HAVING COUNT(*) > 1;

SELECT Name, COUNT(*) AS Cnt
FROM dbo.Roles
GROUP BY Name
HAVING COUNT(*) > 1;

SELECT DoctorId, SpecialtyId, COUNT(*) AS Cnt
FROM dbo.DoctorSpecialties
GROUP BY DoctorId, SpecialtyId
HAVING COUNT(*) > 1;
```

Resolve duplicates before migration; do not blindly delete clinical/account data.

## 6. Apply and verify the update

1. Back up the development database.
2. Check for duplicates using the SQL above.
3. Start Identity.Api in Development. It applies its pending migration and seeds roles/admin account.
4. Start Doctor.Api. It applies its directory-index migration.
5. Start the remaining services and Gateway.
6. Start MediCare.Web, sign in using the local admin credentials above, then open `/Admin`.
7. Check browser Network requests for `GET /api/admin/users`, `GET /api/patients`, and `GET /api/doctors`.
8. Test edits with one development record and confirm the relevant service/database changes.
9. Force a controlled failing request in Development and verify the response header and browser console include `X-Correlation-Id`; search that ID in Seq/terminal logs.

The SignalR browser bundle is also restored from the npm package included in the supplied archive; the served `wwwroot/lib/signalr.min.js` is no longer the package-download error text.\n\nThe changes are source-level updates. Build and runtime verification must be performed on the developer machine against its configured SQL Server instance; a successful code edit alone does not prove that existing database data is migration-ready.
