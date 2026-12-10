# Admin doctor management

## UI routes

- `/Admin` — doctor list includes Create, View/Edit, and Delete profile actions.
- `/Doctors/Create` — HTML Helper-based Razor form to provision a Doctor login and profile.
- `/Doctors/Edit/{id}` — HTML Helper-based Razor form to edit professional details and add a specialty or availability window.

The Razor pages use `Api` from `wwwroot/js/core/api.js` so the browser forwards the signed-in bearer token. The client-side role check is for user experience only; authorization is enforced by the API.

## API contract

- `POST /api/admin/users/doctors` — Admin-only; creates an identity account with the role fixed to `Doctor`.
- `DELETE /api/admin/users/doctors/{id}` — Admin-only compensating cleanup for a newly provisioned Doctor account when the multi-service create workflow fails.
- `GET /api/doctors/specialties` — lists specialties for dropdowns.
- `POST /api/doctors` — Admin-only profile creation; request `UserId` is the new doctor's identity account ID.
- `PUT /api/doctors/{id}` — Admin-only update; updates names, license, fee, experience, bio and optional verification.
- `POST /api/doctors/{id}/specialties` — associates a specialty.
- `POST /api/doctors/{id}/availability` — adds a weekly weekday/time window.
- `DELETE /api/doctors/{id}` — deletes the doctor profile and related specialty/availability rows; the identity login account is retained.

## Identity distinction

`DoctorProfile.UserId` must reference the doctor's Doctor-role account. The authenticated Admin is the actor performing the operation; it must not be placed in `DoctorProfile.UserId`. If actor-level audit history is required, store the Admin ID separately in audit records.

## Availability model limitation

The UI requires a calendar date, start time, end time, and slot duration. The current `AvailabilitySlot` domain entity stores a recurring weekly window (`DayOfWeek`, `StartTime`, `EndTime`, `SlotMinutes`), not a one-time calendar date. The form maps the selected date to its weekday. To persist date-specific availability, introduce a date-aware entity/command and database migration rather than silently treating a weekly window as a single-date slot.

## Verification

Run `python tests/doctor_management_sanity.py` for source-contract sanity checks. The project should also be built and its .NET tests run in a .NET 10 SDK environment. The current working environment does not have `dotnet` installed, and the uploaded solution does not contain an existing .NET test project, so those checks cannot be reported as passing here.
