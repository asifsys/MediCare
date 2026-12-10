

MediCare
Hospital Management & Telemedicine Platform
Technical Architecture • Functional Workflows • Data & Security Guide
 
Illustrative dashboard reconstruction from source Razor markup; not a live screenshot.
Prepared from uploaded MediCare.zip
Source review edition • 09 December 2026
 
Document control and reading guide
Item	Description
Application	MediCare – online medical platform for appointments, telemedicine, examinations, QA review, billing and reports.
Source reviewed	MediCare.zip: README and docs, C# projects, controllers, domain models, EF configurations, Razor views, JavaScript, project files and tests.
Method	Static source and configuration review. This is not a claim that all services were launched or production-tested.
Audience	Hospital administrators, product owners, developers, QA, solution architects and operations teams.
Evidence labels	Implemented = evidenced in source. Partial / limitation = incomplete or qualified in repository notes. Recommendation = proposed enhancement.

Important: The archive contains UI markup but no verified live production screenshot. The dashboard and sidebar images in this document are clearly labelled illustrative reconstructions; their sample values are fictional.
Contents
•	1. Executive summary and use cases
•	2. Application scope and user roles
•	3. Technology stack
•	4. Architecture and microservice catalogue
•	5. Dashboard and sidebar
•	6. Business workflows and logical operation steps
•	7. Database ownership and relationships
•	8. Security and authorization
•	9. Validation techniques and business rules
•	10. Integrations and observability
•	11. Setup and test evidence
•	12. Known gaps and recommendations
•	13. Source file guide and glossary
1. Executive summary and business purpose
MediCare is a web-based healthcare platform intended to coordinate the patient journey from registration and doctor discovery through appointment booking, physical or virtual consultation, clinical examination, quality review, payment recording and final report access. The repository implements an ASP.NET Core MVC front end backed by nine ASP.NET Core API microservices behind a YARP reverse-proxy gateway.
Four primary roles are defined: Patient, Doctor, QA and Admin. The application separates service responsibilities and database ownership. Role-aware menus improve usability, while API authorization and resource ownership checks are the actual security boundary.
1.1 Where the application can be used
Use context	Application support	Operational note
Hospitals / clinics	Doctor directory, patient profiles, appointments and clinical records.	Requires hospital-specific configuration, clinical governance and production hardening.
Outpatient departments	Appointment scheduling, confirmation and encounter documentation.	Availability is recurring weekly windows in current Doctor domain.
Telemedicine clinics	Video consultation, presence, chat and doctor examination flow.	WebRTC is default; TURN may be required in restrictive networks.
Clinical QA teams	Checklist review, return-for-correction, reviewer details and audit history.	Four QA checklist areas are implemented in the described workflow.
Billing / front desk	QA-approved examination bills and staff-recorded payment details.	This workflow is not the same as online Stripe checkout.
Patient portal	Final examination reports and uploaded medical documents.	Examination report is withheld until finalization.
Hospital management	Doctor monthly statistics and Excel export.	Reports are based on examination workflow data.

1.2 Business objectives
•	Reduce manual coordination among reception, doctors, QA and billing.
•	Provide a traceable appointment-to-report workflow.
•	Support in-person and virtual consultations.
•	Separate service responsibilities and data ownership.
•	Provide operational diagnostics through health checks, correlation IDs and structured logs.
2. Application scope and user roles
Role	Provisioning	Main capabilities described in source
Patient	Self-registration; server assigns Patient role.	Maintain own profile; search doctors; book / cancel own appointments; join own video visit; view own finalized reports and payment status.
Doctor	Created by Admin through doctor provisioning.	Confirm appointments; conduct physical / virtual examination; record clinical notes; submit to QA; view own monthly report; upload supporting documents.
QA	Created by Admin as QA reviewer.	Review submitted examinations; verify four checklist areas; approve or return with comments; confirm amount; record payment in review workflow; view management report.
Admin	Seeded in Development; production provisioning should be controlled.	Manage doctor and QA accounts; administration and monitoring; broad examination, billing and reporting operations.

Identity places role claims in the signed JWT. Protected APIs use [Authorize(Roles=...)] and ownership checks for user-specific resources. Browser menu filtering is a usability feature only.
3. Technology stack
Layer	Technologies evidenced	Purpose
Runtime	C#, .NET 10 (net10.0)	MVC app, APIs and shared libraries.
UI	ASP.NET Core MVC, Razor, HTML, CSS, JavaScript, jQuery, Bootstrap	Page shells, forms, dashboard and interactive UI.
API edge	YARP Reverse Proxy	Single entry point and path-based routing.
API	ASP.NET Core Web API, REST/JSON, Swagger / Swashbuckle	Service contracts and API testing.
Database	SQL Server, EF Core, Dapper, Microsoft.Data.SqlClient	Service-owned relational persistence and query access.
Identity	JWT Bearer, BCrypt.Net-Next, role claims, refresh tokens	Authentication and API authorization.
Patterns	MediatR, FluentValidation, Repository, Unit of Work, domain entities	Use-case dispatch, validation and persistence organization.
Messaging	RabbitMQ, MassTransit, EF Core outbox/inbox packages	Asynchronous integration capability; publisher coverage is incomplete.
Coordination	Redis / StackExchange.Redis; RedLock.net package	Distributed booking lock / coordination.
Realtime / video	SignalR, WebRTC, optional Twilio Video	Presence, chat and video session signalling / media.
Payments	Stripe.net package; staff-recorded examination payment	Stripe package exists but is not connected to examination bill finalization.
File storage	Local storage and Azure Blob Storage provider	Uploaded reports and document metadata.
Notifications	Notification API, MailKit, Twilio package	Configured notification delivery channels.
Observability	Serilog, Seq, correlation middleware, health checks	Structured logs and cross-service troubleshooting.
Testing	xUnit, Playwright / Node scripts, Python sanity checks	Domain tests, browser-contract tests and wiring checks.

3.1 Architectural patterns
•	Microservices: independently deployed API projects and separate SQL databases.
•	MediatR command / query handlers are used in multiple services (CQRS-style organization).
•	Repository and Unit of Work abstractions are present.
•	Examination state transitions and payment rules are encapsulated in the Examination domain model.
•	Shared resilience building blocks and Polly / Http resilience packages are present.
•	MassTransit outbox / consumer infrastructure exists in selected services; verify actual publishers and subscriptions per event.
4. System architecture and microservice catalogue
 
Logical architecture based on README, gateway route configuration and service registrations.
Component	Local port	Responsibility
MediCare.Web	5000	MVC front end, dashboard, forms, role-aware menu and browser API client.
MediCare.Gateway	7201	YARP routes /api paths and SignalR hubs to downstream services.
Identity.Api	7101	Registration, login, JWT / refresh tokens and role identity.
Patient.Api	7102	Patient profile and patient-related information.
Doctor.Api	7103	Doctor profile, specialties and recurring availability.
Appointment.Api	7104	Booking, appointment retrieval, confirmation, cancellation and rescheduling.
Payment.Api	7105	Payment / invoice API and related persistence.
Report.Api	7106	Uploaded reports, metadata, downloads and sharing.
Notification.Api	7107	Notification records and configured delivery channels.
Telemedicine.Api	7108	Telemedicine sessions, SignalR hub, presence and video provider abstraction.
Examination.Api	7109	Clinical examination, QA, bill recording, final report and monthly doctor report.

4.1 Service domain data
Service	Main domain concepts visible in source	Operations
Identity	User, roles, token service, refresh token	Register, login, refresh, logout, Admin create Doctor / QA.
Patient	Patient profile, medical history, allergy features	Create / update profile and retrieve patient information.
Doctor	DoctorProfile, Specialty, DoctorSpecialty, AvailabilitySlot, TimeOff	Search, profile CRUD, specialties and weekly availability.
Appointment	AppointmentRecord, AppointmentStatusHistory, OutboxMessage	Book, list, search, confirm, cancel, reschedule and status updates.
Payment	Invoice / payment repositories	Invoice and payment API operations.
Report	ReportRecord, ReportShare, Prescription	Upload, list, retrieve, share and download documents.
Notification	Notification records and delivery integration	Create / retrieve notifications and deliver through configured channels.
Telemedicine	TelemedSession, SignalR hub, video providers	Start / get / end session; presence and signalling.
Examination	ExaminationRecord, ExaminationStatusLog, clinical and payment fields	Start, update, submit, QA approve / return, record payment, finalize and export reports.

Database boundary: README states one database per service. A patient / doctor / appointment ID may be stored as a cross-service reference, but a foreign key cannot enforce referential integrity across independently owned databases. Validate cross-service references through API calls and workflow logic.
5. Dashboard and sidebar
5.1 Main dashboard
 
Illustrative reconstruction. Home/Index.cshtml defines four statistic tiles, a Recent Appointments grid and role-specific Quick Actions. Sample counts and appointment rows above are fictional.
Dashboard area	Source-defined behaviour
Appointments	Count uses Appointment API /appointments/mine; recent grid uses DynamicGrid.
Reports	Combines uploaded Report API documents and finalized examination reports.
Unpaid invoices	Counts examination records in PaymentPending state.
Notifications	Shows unread notification count.
Quick Actions	Patient: book / appointments / examinations / reports. Doctor: appointments / examinations / monthly report / upload. QA: review / doctor report. Admin: examinations & payments / reports / administration / logs / billing.

5.2 Sidebar and navigation
 
The source sidebar defines all navigation items; sidebar.js hides items not matching the signed-in role.
The Razor partial _Sidebar.cshtml defines menu labels, routes and allowed roles. sidebar.js reads the role through the browser authentication helper, filters visible links, highlights the active route and displays the user's name and role. Menu items include Dashboard, Book Appointment, Appointments, Find Doctor, My Examinations, Examinations, QA Review, Doctor Report, Reports, Billing, Notifications, Administration and Correlation Logs.
Security note: hiding a link does not secure a page or API. Direct URL access and direct API requests must be blocked by server-side authorization.
6. Business workflows and logical operation steps
6.1 Registration and sign-in
1.	Browser opens the MVC application and presents the login / registration modal.
2.	Registration request is routed through Gateway to Identity.Api.
3.	Identity validates the registration request and creates a Patient account; public registration does not allow the caller to self-assign Admin or Doctor.
4.	Login validates credentials and returns access / refresh tokens and user / role claims.
5.	Browser stores token values in sessionStorage and attaches the access token as Authorization: Bearer on API requests.
6.	When access token expires, browser attempts refresh; if refresh fails, it clears the session and returns to sign-in.
6.2 Appointment booking
 
Logical flow reconstructed from booking handlers, validators, Doctor availability model and implementation notes.
Doctor availability is represented as recurring weekly windows (weekday, start, end and slot duration). Booking UI requests offered slots and removes already-taken slots over the next 14 days. Appointment.Api coordinates booking with Redis and persists the appointment in its own database. The source notes that the fee is currently typed by the browser and not verified by Appointment.Api; QA confirms the amount before payment as a mitigation.
6.3 Examination, QA, payment and report
 
Workflow based on ExaminationRecord state machine and docs/BILLS-REPORTS-TRACING.md.
Current state	Allowed transition	Meaning
Draft	SubmittedForQa	Doctor prepares clinical notes; editable while Draft.
SubmittedForQa	QaReturned or PaymentPending	QA checks complaint, vitals, diagnosis and treatment plan.
QaReturned	SubmittedForQa	Doctor corrects and resubmits.
PaymentPending	Finalized	Admin / QA records payment and domain checks pass.
Finalized	No further transition	Final report is available; appointment is marked Completed.

ExaminationRecord stores appointment, patient and doctor identifiers; physical / virtual mode; clinical observations; QA reviewer details; payment details; row version and status history. Report number is assigned on finalization. Patient clinical report visibility is gated until the examination is Finalized.
6.4 Telemedicine session
7.	A confirmed video appointment is opened by the doctor and patient.
8.	Telemedicine API validates the appointment relationship and permitted participants.
9.	SignalR hub handles signalling, presence and chat coordination; WebRTC is the default media provider.
10.	Doctor documents the examination during or after the call and ends the session.
11.	Twilio is an optional provider requiring credentials. TURN infrastructure may be needed where direct WebRTC connectivity fails.
6.5 Uploaded reports and notifications
Report.Api handles uploaded supporting documents such as lab results, prescriptions, radiology and discharge summaries. These differ from the generated final examination report. Notification.Api stores notifications and supports configured delivery integrations. The implementation notes state that workflow notifications currently use direct internal API calls because RabbitMQ consumers exist without matching publishers for several expected events.
7. Database ownership and relational design
Database	Owning service	Example data
MediCare_Identity	Identity.Api	User credentials / password hashes, roles and refresh token state.
MediCare_Patient	Patient.Api	Patient profile, allergy and medical history.
MediCare_Doctor	Doctor.Api	Doctor profile, specialty links, availability and time-off.
MediCare_Appointment	Appointment.Api	Appointment, status history and outbox-related records.
MediCare_Payment	Payment.Api	Invoice and payment records.
MediCare_Report	Report.Api	Report metadata, prescription metadata and sharing records.
MediCare_Notification	Notification.Api	Notification and delivery state.
MediCare_Telemed	Telemedicine.Api	Telemedicine sessions and state.
MediCare_Examination	Examination.Api	Clinical examination, QA/payment data and audit history.

7.1 Important logical relationships
Relationship	Type / enforcement
DoctorProfile – Specialty	Many-to-many association through DoctorSpecialty.
DoctorProfile – AvailabilitySlot	One doctor to multiple recurring weekly availability slots.
Appointment – AppointmentStatusHistory	One appointment to multiple status history records.
Appointment – ExaminationRecord	Business link by AppointmentId; one examination per appointment is enforced by a unique index in Examination service.
ExaminationRecord – ExaminationStatusLog	One examination to multiple audit / status transition rows.
Examination – patient / doctor / QA identity	Cross-service IDs and snapshots; identity data is not a cross-database foreign key.
ReportRecord – ReportShare	Report metadata relates to one or more sharing records.
TelemedSession – Appointment	Session linked to appointment; participant access validated by service logic.

7.2 Logical relational operation steps
12.	Identify the service that owns the entity; do not write directly to another service's database.
13.	Authenticate the caller and validate role plus resource ownership.
14.	Load the aggregate / entity through its repository or query path.
15.	Run request validation and domain business rules; reject illegal state transitions.
16.	Persist changes in the owning service database using its EF Core / Dapper and transaction strategy.
17.	For cross-service operations, call the owning API or publish a configured integration event; do not assume a distributed SQL transaction.
18.	Write status / audit history and propagate the correlation ID where implemented.
19.	Return a DTO / API response contract rather than exposing persistence entities.
20.	Update the UI only after confirmed success; show actionable error details and reference ID on failure.
7.3 Database migration and consistency notes
README warns against pointing all services at one shared database. Payment and other MassTransit EF outbox services create InboxState / OutboxState / OutboxMessage infrastructure tables; shared databases can collide. Keep databases isolated. The README also says Appointment, Report, Notification, Telemedicine and Examination currently use EnsureCreated rather than migration folders. This is convenient for initial creation but is not a mature schema-evolution strategy; standardize controlled per-service migrations before production.
8. Security, authentication and authorization
Control	Evidence in source	Assessment
JWT bearer authentication	Services configure JwtBearer and validate issuer, audience, signing key and token lifetime.	Implemented in APIs; environment-specific key management is essential.
Role-based authorization	[Authorize(Roles=...)] on protected API controllers / actions; role claims issued in JWT.	Implemented on many sensitive operations; review every endpoint and policy.
Ownership checks	Implementation notes describe own-appointment and own-video-room checks.	Key defence against IDOR; test every resource-by-ID endpoint.
Password hashing	Identity User domain uses BCrypt.Net-Next HashPassword / Verify.	Password hashes rather than plaintext are stored.
Refresh / logout	Identity exposes refresh / logout endpoints; browser retries after 401.	Validate rotation, revocation, reuse detection and storage.
Signing key validation	Identity requires signing key and validates minimum length of 32 characters.	Use high-entropy secrets in secret manager; never commit production key.
CORS	Gateway uses explicit allowed origins; services avoid duplicate browser CORS headers.	Restrict to trusted deployment hosts.
Correlation ID	Browser adds X-Correlation-Id; gateway and service middleware propagate it.	Never log bearer tokens, refresh tokens or patient-sensitive query strings.
Transport	Web app config enables HTTPS redirection and HSTS outside Development.	Enforce HTTPS across production browser-to-gateway and internal links.
Internal API key	Notification internal API key shared by configured caller services.	Rotate and store securely; consider stronger service-to-service identity.

8.1 Security review points
•	Browser stores access and refresh tokens in sessionStorage. JavaScript can read this storage; an XSS flaw could expose tokens. Consider a Backend-for-Frontend using Secure, HttpOnly, SameSite cookies, CSP and a deliberate CSRF strategy.
•	The MVC application mainly serves page shells; API authorization is the primary data boundary. Add server-side MVC authorization if sensitive server-rendered data or future changes require it.
•	SignalR access tokens may be passed in query strings for WebSocket negotiation. Ensure proxy and application logs redact query strings.
•	Development Admin / QA seed credentials are documented in repository configuration. Never use these credentials in production; replace them in local and deployed environments.
•	README states Google / Microsoft sign-in buttons exist but the corresponding OAuth endpoints are not implemented.
•	Review CORS, JWT signing keys, Notification API key, SMTP, Twilio, Stripe and database credentials before deployment.
•	Clinical data requires retention, consent, access auditing, encryption at rest, backup / restore, least privilege and incident response policies.
9. Validation techniques and business rules
Validation layer	Technique	Examples / notes
Browser UI	HTML constraints, jQuery validation / unobtrusive validation, JavaScript checks and toast messages.	User feedback only; browser validation can be bypassed.
API request	FluentValidation validators registered in services; MediatR ValidationBehaviour in use-case pipelines.	Registration / login, doctor create/update, availability, booking / cancellation, report upload and telemedicine start.
Domain	Explicit domain methods, state checks and business invariants.	ExaminationRecord validates status transitions, clinical ranges and payment rules.
Database	Unique indexes, EF configuration and concurrency row version.	One examination per appointment; row version protects concurrent update scenarios.
Operational	Redis distributed booking lock and service health checks.	Redis is a hard dependency for Appointment booking.

9.1 Examination rules evidenced in source
•	Clinical observations are range-checked, including systolic / diastolic pressure, heart rate, respiratory rate and oxygen saturation.
•	Clinical notes can be edited only while Draft or QaReturned.
•	Only explicitly allowed state transitions are accepted; invalid transitions result in a workflow conflict.
•	QA verifies complaint, vitals, diagnosis and treatment plan.
•	Payment must be at least the amount due; Card / UPI / Online require a reference; duplicate payment is prevented.
•	A returned examination does not issue a bill until QA approves it again.
•	Patient access to final clinical report is restricted until Finalized.
10. Integrations and observability
Integration	Current purpose	Caveat
YARP Gateway	Single routing entry for APIs and SignalR hubs.	Keep routes, ports and deployment config aligned.
RabbitMQ / MassTransit	Event bus packages, consumers and outbox support in selected services.	Repository notes identify missing publishers for some events.
Redis	Distributed booking lock / coordination.	Booking depends on Redis; monitor readiness.
SignalR	Notification and telemedicine hubs; realtime presence / signalling.	Secure hub authorization and redact query-string tokens.
WebRTC / Twilio	Browser-to-browser video default; optional Twilio provider.	TURN may be needed; Twilio needs credentials.
Seq / Serilog	Structured logs and cross-service correlation search.	Seq optional locally; secure and retain appropriately.
Health checks	/health/ready and, for most services, /health/live.	Monitor downstream dependencies and alert.
Azure Blob / local storage	Report file storage provider abstraction.	Add file size/type limits, access control, malware scanning and backups.

10.1 Troubleshooting using a correlation ID
21.	Reproduce the failure and capture the Reference ID shown in the UI toast.
22.	Open Admin → Administration → Correlation / Logs and inspect System Status.
23.	Run the tracing check to verify browser, CORS and gateway propagation.
24.	Select the failed request and search the correlation ID in Seq or service console logs.
25.	If no downstream service log exists, check gateway route, service process, port and firewall.
26.	If a service log exists, inspect the exception / validation result in that service. Do not treat 502 / 503 as an empty dataset.
11. Setup and test evidence
11.1 Local prerequisites
•	.NET 10 SDK and dotnet-ef tool.
•	SQL Server; update each service connection string for the target environment.
•	RabbitMQ for services configured to use messaging.
•	Redis-compatible server for Appointment booking.
•	Optional Seq for centralized logs.
•	Optional SMTP test relay; configure Twilio / Stripe / Azure Blob only when those providers are enabled.
11.2 Local service URLs in README
Project	URL
MediCare.Web	http://localhost:5000
MediCare.Gateway	http://localhost:7201
Identity.Api	http://localhost:7101
Patient.Api	http://localhost:7102
Doctor.Api	http://localhost:7103
Appointment.Api	http://localhost:7104
Payment.Api	http://localhost:7105
Report.Api	http://localhost:7106
Notification.Api	http://localhost:7107
Telemedicine.Api	http://localhost:7108
Examination.Api	http://localhost:7109

The repository provides scripts/start-all.ps1 and scripts/stop-all.ps1 plus a Visual Studio multi-start profile. Services expose health checks; Swagger is enabled in Development.
11.3 Test evidence and limits
The repository's IMPLEMENTATION-NOTES.md reports: Web project compilation in the original environment; 21 examination business-rule tests; browser workflow checks against a mock gateway; telehealth checks using a mock SignalR hub; and wiring checks for ports, databases, JWT, gateway routes, roles and JavaScript syntax. The same notes explicitly state that real services running together, SQL / EF behaviour, RabbitMQ / Redis interaction, real ClosedXML output and Twilio were not verified in that environment.
These are statements from repository documentation, not a fresh test execution performed while preparing this document. Before release, run a clean .NET 10 build, per-service database / migration checks, infrastructure integration tests and browser end-to-end tests against real APIs.
12. Known limitations and recommendations
Priority	Source-documented gap	Recommended action
Critical	Real infrastructure and full real-service integration were not verified in implementation notes.	Build CI with SQL Server, RabbitMQ and Redis integration tests; run full E2E tests against real services.
Critical	Browser bearer / refresh tokens in sessionStorage.	Evaluate BFF + HttpOnly cookies, CSP, XSS hardening, refresh rotation and CSRF strategy.
High	Appointment fee is browser-supplied and not verified by Appointment.Api.	Fetch authoritative fee from Doctor.Api and snapshot server-side at booking.
High	Stripe flow is not connected to examination bill finalization.	Integrate verified payment webhook / idempotent event with Examination payment recording.
High	Google / Microsoft OAuth endpoints are not implemented.	Complete secure provider callbacks and account linking, or remove inactive buttons.
High	RabbitMQ consumers exist without all corresponding publishers.	Define event contracts, add publishers / outbox tests or remove unused consumers.
High	Some services use EnsureCreated rather than migrations.	Adopt controlled per-service EF migrations with deployment and rollback plan.
High	Production privacy / security controls require validation.	Add secret manager, TLS, encryption at rest, PHI audit, retention, backups and security testing.
Medium	Availability is recurring weekly; selected date maps to weekday.	Add date-specific exceptions, holidays and one-off availability if needed.
Medium	WebRTC may fail behind restrictive NAT / firewall without TURN.	Deploy TURN and test hospital / mobile networks.
Medium	Notification delivery is best effort.	Add durable retry, dead-letter handling, delivery status and alerts.

13. Key source files and glossary
Area	Source paths
Overview / run	README.md; MediCare.slnx; scripts/start-all.ps1; scripts/stop-all.ps1
Existing documentation	docs/IMPLEMENTATION-NOTES.md; docs/DATABASE-CHANGES.md; docs/BILLS-REPORTS-TRACING.md; docs/DOCTOR-ADMIN-MANAGEMENT.md
UI / dashboard	src/Web/MediCare.Web/Views/Home/Index.cshtml; Views/Shared/_Layout.cshtml; Views/Shared/_Sidebar.cshtml; wwwroot/js/core/api.js; auth.js; sidebar.js
Gateway	src/Gateway/MediCare.Gateway/Program.cs; appsettings.json
Identity	src/Services/Identity.Api/Program.cs; Domain/User.cs; Infrastructure/TokenService.cs
Appointment	src/Services/Appointment.Api/Features/BookAppointment; Features/Shared/ValidationBehaviour.cs; Infrastructure/AppointmentDbContext.cs
Doctor	src/Services/Doctor.Api/Domain; Features; Infrastructure/DoctorDbContext.cs
Examination	src/Services/Examination.Api/Domain/ExaminationRecord.cs; Controllers/ExaminationsController.cs
Telemedicine	src/Services/Telemedicine.Api/Hub/TelemedHub.cs; Infrastructure/Providers; Controllers/TelemedController.cs
Tests	tests/Examination.Api.Tests; tests/web; tests/medicare_sanity.py (if present)

Term	Meaning
API Gateway	Single entry point routing browser calls to backend services.
JWT	Signed JSON Web Token carrying identity and role claims.
RBAC	Role-based access control.
CQRS	Separating write commands from read queries.
DTO	Data Transfer Object used as an API contract.
EF Core	Object-relational mapper for database mapping and persistence.
Outbox	Pattern for recording messages with database changes for reliable delivery.
Correlation ID	Identifier propagated across components to trace one request.
QA	Quality assurance role reviewing examination completeness.
BFF	Backend for Frontend; server-side component that can hold tokens and issue secure browser cookies.

Final assessment
MediCare has a substantial microservice foundation and a defined patient-to-report business workflow. Strong areas evidenced in source include service separation, role-aware user journeys, an examination state machine with audit history, API-level JWT / role authorization, and correlation-based troubleshooting. Main release risks include incomplete real-infrastructure verification, browser token exposure through sessionStorage, unverified booking fee input, incomplete online payment integration, incomplete event publisher coverage and inconsistent database schema lifecycle. Address these items and complete a production security / privacy review before using real patient data.
Scope disclaimer: this document is a source-based technical review, not a certification of regulatory compliance, clinical safety, penetration-test results or production readiness.
