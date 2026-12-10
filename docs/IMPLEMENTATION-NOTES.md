# MediCare - implementation notes (roles, examination workflow, telehealth, fixes)

This document answers your ten points one by one, explains **why** each change was made, and states plainly what
was and was not tested. Code comments in the changed files explain each section in place.

## 0. Read this first: what was verified and what was not

The environment used to produce this zip had **no access to NuGet, SQL Server, RabbitMQ or Redis**, so the full
solution could not be built or started as one system. Be aware of that when you run it.

| Verified here | How |
|---|---|
| Web project (all Razor views, controllers) compiles | `dotnet build` of MediCare.Web: 0 errors, 0 warnings (built without the Razor runtime-compilation package, which needs NuGet) |
| Examination service C# type-checks | Roslyn against .NET 10 reference assemblies + hand-written stubs of EF Core / ClosedXML (the stubs reflect the API as I know it; a real build is still the final judge) |
| Other edited services parse (syntax) | Roslyn; semantic checks were not possible without their NuGet packages |
| Examination business rules | 21 unit tests, executed (same test file as `tests/Examination.Api.Tests`, run through a tiny xUnit stand-in) |
| Whole user journey in a real browser | 25 checks (Playwright + Chromium) against a **mock** gateway that follows the contracts of the real services |
| Telehealth video | 12 checks: two real browsers with fake cameras establish a WebRTC connection through a mock SignalR hub, chat, presence, room security |
| Wiring (ports, databases, JWT key, routes, roles, JS syntax) | `tests/medicare_sanity.py` |

**Not verified:** the real C# services running together, EF/SQL behaviour, RabbitMQ/Redis interaction, ClosedXML's
real Excel output, Twilio. The browser tests prove the UI and the contracts; they do not prove the C# endpoints.
Please run the first-run checklist in section 9 and tell me what fails.

## 0b. Second pass: problems you reported after the first delivery

You were right that testing was incomplete: my browser tests ran against a mock API, so they could not reveal problems in how the real services
fit together. Findings from reading the real code:

| Reported | Cause found | Fix |
|---|---|---|
| Lists (Appointments, Reports, Billing, Notifications) and dashboard empty | (a) Pages requested their data when the HTML loaded, **before sign-in**; after logging in without a reload they stayed empty. (b) Failures were swallowed, so a stopped service looked like "no data". (c) Billing and Notifications are filled only by RabbitMQ events and **nothing in the solution publishes those events**. (d) Report download used a plain link without the token (401). (e) The appointment status filter compared a name with a number column (HTTP 500) | Grids and dashboard load after sign-in; every list now says why it failed (service down / session expired / no permission) with a Retry button; bills come from the examination workflow; notifications are created by direct calls; downloads send the token; filter fixed |
| Dashboard has no values | same (a) and (c) | tiles now count real sources (appointments, final reports + uploads, bills awaiting payment, unread notifications) and show "service unavailable" instead of blank |
| Date and time slot not working when booking | the slot picker needed two services at once; if the appointment service failed, nothing showed. A doctor without published weekly availability also gave an empty picker. I cannot tell from here which of these happened on your machine | doctor slots and booked times load independently, clear messages say what is missing, and there is always a "request a specific date and time" box |
| Correlation/logs not correct | the gateway did not expose `X-Correlation-Id` to the browser, did not create one, and logged nothing; Identity and Examination did not log to Seq; the Logs page was static text | fixed; the page now shows system status, a tracing check, your recent request IDs and a one-click Seq search |
| How bills / reports are generated | not documented, and bills never existed | `docs/BILLS-REPORTS-TRACING.md` |

Also fixed on the way: any signed-in user could cancel anyone's appointment and a doctor could confirm another doctor's (ownership is now checked).

Additional automated checks (all pass here): 16 browser checks reproducing these problems (`tests/web/e2e/run-regression.js`), unit tests now 21, wiring checks extended.
Still not verifiable here: the real services together. Run `http://localhost:7201/api/system/status` first when something looks wrong.

## 1. Your ten points

| # | Your point | What was done |
|---|---|---|
| 1 | Differentiate user / admin / patient logins | Four roles with server-side enforcement; see section 3 |
| 2 | Admin "new doctor" throws a network error | Most likely cause found and fixed (section 2, item A); the page now names the failing step and gives a clear message for real network failures |
| 3 | Some services are not properly connected | Five concrete causes fixed (section 2, items B-F) |
| 4 | Telehealth is not interactive | Built-in WebRTC video + chat + presence + exam panel (section 5) |
| 5 | Examination page -> QA -> final submission -> payment -> final report | New Examination service and screens (section 4) |
| 6 | Report: who examined, when, how long, physical or virtual, suggestion / revisit | Final report page (printable) |
| 7 | Doctor-wise monthly counts and an Excel report | `/Examinations/Reports` with Excel download |
| 8 | Patient creates appointments after login | Patient profile gate + slot-based booking page (section 6) |
| 9 | Check the database, comment each section, unit and sanity tests | `docs/DATABASE-CHANGES.md`, code comments, tests in section 0 |
| 10 | Find existing issues, fix or suggest | Section 2 (fixed) and section 10 (suggestions) |

## 2. Root causes found in the existing code

Each of these was visible in the source; none needed a guess about your machine, except where noted.

**A. Doctor creation fails (point 2). Confidence: high that this is a real defect on this path, not certain it is the
exact error you saw.** Creating a doctor adds a specialty and an availability slot to the doctor aggregate and then
called `DbSet.Update()`. The new child rows get their Guid in the constructor; EF Core therefore assumed they
already existed, issued an `UPDATE` that matched 0 rows and threw `DbUpdateConcurrencyException` (HTTP 500). The
page's cleanup then deleted the half-created account, so it looked like "it just fails".
Fix: Guid keys are declared application-assigned (`GuidKeyConvention`), and repository `Update()` no longer
re-attaches an already-tracked aggregate. Same defect fixed for appointment confirm/cancel/reschedule, patient
allergies/history and report sharing. If you still see an error, open the browser's Network tab: the page now shows
`Doctor creation failed while <step>: <reason>`, and a status-0 failure prints which URL did not answer.

**B. Every service shared one database (`MediCare`).** The per-service names were commented out. Tables, EF
migration history and MassTransit outbox tables collide. Each service is back on its own database.

**C. Four services had no tables.** Appointment, Notification, Report and Telemedicine have no migrations, so
`MigrateAsync()` did nothing and their tables never existed. They now create the schema from the model on start.

**D. JWT claim `sub` was remapped.** ASP.NET renames `sub` to a long claim name, but Appointment, Report, Payment,
Notification and Telemedicine read `"sub"`: user id was null -> HTTP 500 on booking, listing appointments and
joining video. `MapInboundClaims = false` in every service.

**E. Sessions died after 15 minutes.** The web client calls `/auth/refresh` and `/auth/logout`; Identity had neither.
Both added (refresh tokens rotate).

**F. Telehealth could never start.** (1) Telemedicine called Appointment.Api without the user's token -> 401 ->
"appointment not found" every time. (2) Appointment JSON sent enums as numbers; Telemedicine and the UI expected
`"Video"`/`"Confirmed"`, so Join/Confirm buttons never appeared. (3) Twilio credentials were placeholders.
(4) The booking screen stored the doctor's *profile* id while everything else uses the doctor's *login* id, so a
doctor never saw their own appointments. (5) Nobody could confirm a pending appointment (no button).

**G. Security gaps closed:** `POST /api/doctors` was open to any caller (the `[Authorize]` was commented out);
any signed-in user could read any appointment by id; any signed-in user could join any video room; unknown
exceptions such as "not found" were reported as HTTP 500.

**H. Patients had no medical profile** (registration creates only a login), so there was nobody to examine. A
mandatory profile form now appears after a patient's first login.

## 3. Roles: how the logins differ

| Role | Created by | Can do |
|---|---|---|
| Patient | self-registration | book/cancel own appointments, join own video visit, read own final reports, see "payment due" |
| Doctor | Admin (Create Doctor) | confirm appointments, run telehealth, examine, submit to QA, own monthly report |
| QA | Admin (Create QA reviewer) | review submitted examinations (approve or return), confirm the amount, doctor report, record payment |
| Admin | seeded (`AdminSeed`) | everything above except writing a doctor's clinical notes; manage users/doctors |

How it is enforced: Identity puts the role in the signed JWT; every API checks it (`[Authorize(Roles=...)]` plus
ownership checks such as "a doctor only sees their own examinations"). The web app reads the same claim to show the
right menu and to replace a forbidden page with an "Access restricted" notice. Hiding menu items is a convenience;
the APIs are the real protection.

Development logins (from `appsettings.Development.json`, **change them**): `admin@medicare.local` /
`ChangeThis_Admin_2026!` and `qa@medicare.local` / `ChangeThis_Qa_2026!`. Create the doctor from Admin -> Create
Doctor; patients register themselves.

## 4. Examination workflow

```
Doctor starts exam (from an appointment: physical or telehealth)      status: Draft
  -> doctor fills the form and submits                                 SubmittedForQa   (end time + minutes taken fixed)
       QA checks 4 items; returns with a comment  -> QaReturned (doctor fixes, resubmits)
       QA approves ("final submission"; QA also confirms the amount)  -> PaymentPending
  -> Admin/QA records payment (method + reference)                     -> Finalized: report number issued,
                                                                          appointment marked Completed
```

* One examination per appointment (unique index), concurrency-protected (row version).
* Every step is written to an audit trail (who, role, when, note), shown on the review screen.
* A patient sees nothing clinical until the examination is Finalized.
* Rules live in `Examination.Api/Domain/ExaminationRecord.cs` and are unit-tested.
* **Payment is recorded by staff** (cash desk / reconciled card or UPI reference). I did not connect the existing
  Stripe flow because it cannot be tested here. The seam is one domain method (`RecordPayment`); a payment webhook
  could call it.

Screens: `/Examinations` (list, role-aware), `/Examinations/Edit/{id}` (doctor form), `/Examinations/Review/{id}`
(QA checklist, payment, history), `/Examinations/Report/{id}` (printable final report: patient, doctor,
appointment time, mode physical/virtual, start/end, time taken, vitals, findings, diagnosis, treatment,
final suggestion, revisit date, QA verifier, payment).

## 5. Telehealth

Default provider is **WebRTC**: video goes directly between the two browsers; the server only relays set-up
messages through the existing SignalR hub and enforces that only the appointment's doctor and patient can join.
No account or key is needed. `Video:Provider = "Twilio"` switches back to Twilio (needs real credentials).

Doctor flow: Appointments page shows a live "patient online / not yet" badge for confirmed video visits; the doctor
opens the room, the Examination tab lets them take notes during the call, and "End consultation" closes the room
for both. Chat is built in. The patient joins from their appointment list once the doctor has confirmed.

Limitation: without a TURN server, users behind strict firewalls/symmetric NAT may not connect. Add TURN entries to
`Telehealth:IceServers` in the web app's appsettings, e.g.
`"Telehealth": { "IceServers": [ { "urls": "turn:your.host:3478", "username": "u", "credential": "p" } ] }`.
Browsers allow camera access only on `http://localhost` or HTTPS.

## 6. Patient booking

After login a patient without a profile gets a short mandatory form. `/Appointments/Book` lists doctors, then only
the times the doctor really offers (weekly availability) that are still free (already-taken times are removed) in
the next 14 days. Times are interpreted in the browser's time zone (single-region assumption). A doctor confirms
the appointment on the Appointments page.

## 7. Reports

`/Examinations/Reports`: pick month/year -> per-doctor totals (total, final, in QA, draft, awaiting payment,
physical, virtual, average minutes, revenue of finalized exams) and every examination in the month.
"Download Excel" returns a workbook with sheets *Doctor Summary* (with totals row) and *Examinations*. Doctors see
only their own row; QA and Admin see all. Month boundaries use the viewer's UTC offset (India 330 min).

## 8. API additions

`POST /api/auth/refresh|logout`, `POST /api/admin/users/qa`, `GET /api/appointments/taken`,
`POST /api/appointments/{id}/start|complete`, `GET /api/patients/by-user/{userId}`,
`GET /api/telemed/appointments/{id}/presence`, and the Examination API
(`/api/examinations`, `/{id}`, `/by-appointment/{id}`, `PUT /{id}`, `/{id}/submit`, `/{id}/qa/approve`,
`/{id}/qa/return`, `/{id}/payment`, `/{id}/report`, `/reports/doctors/monthly[/export]`). Swagger:
http://localhost:7109/swagger.

## 9. First-run checklist

1. SQL Server, RabbitMQ and **Redis** running (Redis is required for booking; RabbitMQ for events).
2. `scripts/start-all.ps1` (starts Examination on 7109 too). Databases are created automatically.
3. Sign in as the admin -> Create Doctor (the create page reports the failing step if anything is wrong) and
   Create QA reviewer.
4. Register a patient in a private window -> complete the profile -> Book Appointment.
5. Doctor: Appointments -> Confirm -> Telehealth or Examine -> Submit to QA.
6. QA: Examinations -> Review -> tick all four -> Approve.
7. Admin: Examinations -> Record payment -> Open final report. Admin: Doctor Report -> Download Excel.

## 10. Remaining issues and suggestions (not changed, or changed only partly)

* **Appointment fee is typed by the browser** at booking and not verified. QA now confirms the amount before
  payment (mitigation); the proper fix is for Appointment.Api to fetch the doctor's fee from Doctor.Api.
* **Connect real payments:** call `RecordPayment` from the Stripe webhook / Payment.Api event.
* Reschedule should verify the caller owns the appointment (cancel and confirm now do).
* SignalR passes the access token in the query string (standard for WebSockets) - keep logs free of query strings.
* Notifications now use direct calls (see BILLS-REPORTS-TRACING.md). The RabbitMQ consumers still exist but nothing publishes to them; either remove them or add publishers.
* Notifications for "submitted for QA" are not sent (there is no list of QA users to address).
* Redis is a hard dependency of booking; consider a clearer startup check/message.
* Doctor availability is entered by an Admin only; a doctor self-service availability page would help.
* `GuidKeyConvention` marks Guid keys application-assigned. EF snapshots of Doctor/Patient list those keys as
  "value generated on add"; I expect no pending-model-change report (SQL Server emits no default for Guid keys) but
  could not run `dotnet ef migrations has-pending-model-changes`. If EF 10 complains at startup, add an empty
  migration (`dotnet ef migrations add SyncGuidKeys`) in Doctor.Api / Patient.Api.
* Existing data in the old shared `MediCare` database is not moved (see DATABASE-CHANGES.md).
